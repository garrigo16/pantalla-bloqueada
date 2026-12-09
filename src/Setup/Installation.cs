using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

// Autor: Miquel Garrigo
internal interface IInstallHost
{
    string StartupCommand { get; set; }
    void StopApplication();
    void Launch(string executable);
}

internal sealed class PackageInstallation
{
    internal readonly string DirectoryPath;
    internal string ExecutablePath { get { return OwnedPath(AppIdentity.ExecutableName); } }
    internal string ExpectedStartup { get { return "\"" + ExecutablePath + "\" --background"; } }
    private readonly byte[] application;
    private readonly byte[] uninstaller;

    internal PackageInstallation(string directory, byte[] app, byte[] remove)
    {
        DirectoryPath = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!string.Equals(Path.GetFileName(DirectoryPath), AppIdentity.DirectoryName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(DirectoryPath, Path.GetPathRoot(DirectoryPath), StringComparison.OrdinalIgnoreCase))
            throw new IOException("La carpeta de instalación no es válida.");
        application = app;
        uninstaller = remove;
    }

    private string OwnedPath(string name)
    {
        string path = Path.GetFullPath(Path.Combine(DirectoryPath, name));
        if (!string.Equals(Path.GetDirectoryName(path), DirectoryPath, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Ruta fuera de la carpeta de la aplicación.");
        if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("No se puede modificar un enlace en la carpeta de la aplicación.");
        return path;
    }

    private void ValidateDirectory()
    {
        if (Directory.Exists(DirectoryPath) && (File.GetAttributes(DirectoryPath) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("La carpeta de la aplicación no puede ser un enlace.");
    }

    internal void Install(IInstallHost host, bool updating = false, string previousSettingsPath = null)
    {
        ValidateDirectory();
        if (application == null || application.Length < 2 || application[0] != 0x4d || application[1] != 0x5a ||
            uninstaller == null || uninstaller.Length < 2 || uninstaller[0] != 0x4d || uninstaller[1] != 0x5a)
            throw new IOException("El paquete está incompleto.");
        var backups = new List<KeyValuePair<string, string>>();
        var staged = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string previousStartup = host.StartupCommand;
        bool existed = Directory.Exists(DirectoryPath);
        bool startupChanged = false, stopped = false, installed = false;
        string previousExecutable = File.Exists(ExecutablePath) ? ExecutablePath : OwnedPath(AppIdentity.LegacyExecutableName);
        string settingsPath = OwnedPath("ajustes.xml");
        bool hasSettings = File.Exists(settingsPath);
        bool isUpdate = updating || hasSettings || File.Exists(previousExecutable);
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            Stage(AppIdentity.ExecutableName, application, staged);
            Stage("Desinstalar.exe", uninstaller, staged);
            if (!hasSettings)
                Stage("ajustes.xml", previousSettingsPath != null && File.Exists(previousSettingsPath)
                    ? File.ReadAllBytes(previousSettingsPath) : AppSettings.DefaultXml(), staged);
            // Comprobar carpeta, permisos y espacio antes de cerrar la instancia que funciona.
            host.StopApplication(); stopped = true;
            foreach (var item in staged) StorePrepared(item.Key, item.Value, backups);
            RemoveLegacyExecutable(backups);
            // Actualizar respeta si el usuario había desactivado el inicio automático.
            bool wasEnabled = StartupRegistration.IsAppCommand(previousStartup);
            if (!isUpdate || (wasEnabled && !string.Equals(previousStartup, ExpectedStartup, StringComparison.OrdinalIgnoreCase)))
            {
                startupChanged = true;
                host.StartupCommand = ExpectedStartup;
            }
            host.Launch(ExecutablePath);
            installed = true;
            UpdateLog.Write("instalacion-completada");
        }
        catch (Exception error)
        {
            UpdateLog.Write("instalacion-revertir", error);
            var failures = new List<Exception>();
            bool executableRestored = true;
            for (int i = backups.Count - 1; i >= 0; i--)
            {
                var item = backups[i];
                try { RestoreFile(item.Key, item.Value); }
                catch (Exception ex)
                {
                    if (string.Equals(item.Key, previousExecutable, StringComparison.OrdinalIgnoreCase)) executableRestored = false;
                    failures.Add(ex);
                    UpdateLog.Write("restaurar-archivo", ex);
                }
            }
            if (startupChanged)
            {
                try { host.StartupCommand = previousStartup; }
                catch (Exception ex) { failures.Add(ex); UpdateLog.Write("restaurar-inicio-automatico", ex); }
            }
            if (stopped && executableRestored && File.Exists(previousExecutable))
            {
                try { host.Launch(previousExecutable); UpdateLog.Write("version-anterior-restaurada"); }
                catch (Exception ex) { failures.Add(ex); UpdateLog.Write("reiniciar-version-anterior", ex); }
            }
            if (failures.Count != 0)
            {
                failures.Insert(0, error);
                throw new IOException("La instalación no pudo completar la recuperación. Consulta actualizador.log.",
                    new AggregateException(failures));
            }
            throw;
        }
        finally
        {
            foreach (var temp in staged.Values) CleanStage(temp);
            if (installed)
                foreach (var item in backups)
                    if (item.Value != null) CleanStage(item.Value);
            if (!existed && Directory.Exists(DirectoryPath) && Directory.GetFileSystemEntries(DirectoryPath).Length == 0)
                Directory.Delete(DirectoryPath, false);
        }
    }

    private void Stage(string name, byte[] data, IDictionary<string, string> staged)
    {
        string temp = OwnedPath(name) + "." + Guid.NewGuid().ToString("N") + ".tmp";
        staged.Add(name, temp);
        File.WriteAllBytes(temp, data);
    }

    private void StorePrepared(string name, string temp, List<KeyValuePair<string, string>> backups)
    {
        string path = OwnedPath(name);
        if (!File.Exists(path))
        {
            RetryFileChange(delegate { File.Move(temp, path); });
            backups.Add(new KeyValuePair<string, string>(path, null));
            return;
        }

        string backup = BackupPath(path);
        try { RetryFileChange(delegate { File.Replace(temp, path, backup); }); }
        finally
        {
            // Si Windows no llegó a mover el original, ese archivo no necesita restauración.
            if (File.Exists(backup)) backups.Add(new KeyValuePair<string, string>(path, backup));
        }
    }

    private void RemoveLegacyExecutable(List<KeyValuePair<string, string>> backups)
    {
        string path = OwnedPath(AppIdentity.LegacyExecutableName);
        if (!File.Exists(path)) return;
        string backup = BackupPath(path);
        RetryFileChange(delegate { File.Move(path, backup); });
        backups.Add(new KeyValuePair<string, string>(path, backup));
    }

    private static string BackupPath(string path) { return path + "." + Guid.NewGuid().ToString("N") + ".bak"; }

    private static void RestoreFile(string path, string backup)
    {
        RetryFileChange(delegate
        {
            if (backup == null) File.Delete(path);
            else if (File.Exists(path)) File.Replace(backup, path, null);
            else File.Move(backup, path);
        });
    }

    private static void RetryFileChange(Action action)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            try { action(); return; }
            catch (IOException ex)
            {
                // Infracción de uso compartido, bloqueo de archivo o imagen aún en memoria.
                int code = ex.HResult;
                bool transient = code == unchecked((int)0x80070020) || code == unchecked((int)0x80070021) ||
                    code == unchecked((int)0x80070497) || code == unchecked((int)0x800704c8);
                if (!transient || watch.ElapsedMilliseconds >= 5000) throw;
                Thread.Sleep(125);
            }
        }
    }

    private static void CleanStage(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) { UpdateLog.Write("limpiar-instalacion", ex); }
    }

    internal void Uninstall(IInstallHost host)
    {
        ValidateDirectory();
        if (Directory.Exists(DirectoryPath)) host.StopApplication();
        string legacyStartup = "\"" + OwnedPath(AppIdentity.LegacyExecutableName) + "\" --background";
        if (string.Equals(host.StartupCommand, ExpectedStartup, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(host.StartupCommand, legacyStartup, StringComparison.OrdinalIgnoreCase)) host.StartupCommand = null;
        foreach (string name in new[] { AppIdentity.ExecutableName, AppIdentity.LegacyExecutableName, "Desinstalar.exe", "ajustes.xml", "updates.xml", "actualizador.log" })
        {
            string path = OwnedPath(name);
            if (File.Exists(path)) File.Delete(path);
        }
        if (Directory.Exists(DirectoryPath) && Directory.GetFileSystemEntries(DirectoryPath).Length == 0)
            Directory.Delete(DirectoryPath, false);
    }
}
