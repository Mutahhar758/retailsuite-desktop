using System;
using System.IO;
using System.Reflection;

namespace ERP.Classes
{
    /// <summary>
    /// .NET 10 ClickOnce-compatible deployment helper replacing legacy System.Deployment.Application.
    /// Reads standard .NET ClickOnce environment variables with graceful fallback for local/debug runs.
    /// </summary>
    public static class DeploymentInfo
    {
        public static bool IsNetworkDeployed
        {
            get
            {
                string val = Environment.GetEnvironmentVariable("ClickOnce_IsNetworkDeployed");
                return bool.TryParse(val, out bool deployed) && deployed;
            }
        }

        public static string CurrentVersion
        {
            get
            {
                string clickOnceVer = Environment.GetEnvironmentVariable("ClickOnce_CurrentVersion");
                if (!string.IsNullOrWhiteSpace(clickOnceVer))
                    return clickOnceVer;

                var asm = Assembly.GetExecutingAssembly();
                var infoAttr = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
                if (infoAttr != null && !string.IsNullOrWhiteSpace(infoAttr.InformationalVersion))
                    return infoAttr.InformationalVersion.Split('+')[0];

                var fileVer = asm.GetCustomAttribute<AssemblyFileVersionAttribute>();
                if (fileVer != null && !string.IsNullOrWhiteSpace(fileVer.Version))
                    return fileVer.Version;

                return asm.GetName().Version?.ToString() ?? "1.0.0.0";
            }
        }

        public static string GetDataDirectory()
        {
            string clickOnceData = Environment.GetEnvironmentVariable("ClickOnce_DataDirectory");
            if (IsNetworkDeployed && !string.IsNullOrWhiteSpace(clickOnceData))
            {
                EnsureDir(clickOnceData);
                return clickOnceData;
            }

            // Use per-user LocalAppData when running installed/read-only, or BaseDirectory if writable
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                string localAppData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BizGripSolutions",
                    "RetailSuite");
                EnsureDir(localAppData);
                return localAppData;
            }
            catch
            {
                EnsureDir(baseDir);
                return baseDir;
            }
        }

        private static void EnsureDir(string path)
        {
            if (!string.IsNullOrWhiteSpace(path) && !Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
    }
}
