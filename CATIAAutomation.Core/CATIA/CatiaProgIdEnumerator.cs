using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace CATIAAutomation.Core.CATIA
{
    /// <summary>
    /// Enumera ProgIDs do CATIA no registro do Windows.
    /// Suporta V5 (R19-R35), V6 e variações de instalação.
    /// </summary>
    public static class CatiaProgIdEnumerator
    {
        private static readonly string[] KnownProgIds = new[]
        {
            "CATIA.Application",
            "Catia.Application",
            "CATIA.Application.1",
            "Catia.Application.1",
            "CATIA.Application.5",
            "CATIA.Application.6",
            "CATIA.Application.7",
            "CATIA.Application.8",
            "CATIA.Application.9",
            "CATIA.Application.10",
            "CATIA.Application.11",
            "CATIA.Application.12",
            "CATIA.Application.13",
            "CATIA.Application.14",
            "CATIA.Application.15",
            "CATIA.Application.16",
            "CATIA.Application.17",
            "CATIA.Application.18",
            "CATIA.Application.19",
            "CATIA.Application.20",
            "CATIA.Application.21",
            "CATIA.Application.22",
            "CATIA.Application.23",
            "CATIA.Application.24",
            "CATIA.Application.25",
            "CATIA.Application.26",
            "CATIA.Application.27",
            "CATIA.Application.28",
            "CATIA.Application.29",
            "CATIA.Application.30",
            "CATIA.Application.31",
            "CATIA.Application.32",
            "CATIA.Application.33",
            "CATIA.Application.34",
            "CATIA.Application.35",
            "Drafting.Application",
            "DELMIA.Application",
            "ENOVIA.Application"
        };

        /// <summary>
        /// Retorna lista de ProgIDs para tentar conexão (prioridade: conhecidos + registro).
        /// </summary>
        public static List<string> GetProgIdsToTry()
        {
            var result = new List<string>(KnownProgIds);
            var fromRegistry = EnumerateFromRegistry();
            foreach (var pid in fromRegistry)
            {
                if (!result.Exists(p => string.Equals(p, pid, StringComparison.OrdinalIgnoreCase)))
                    result.Add(pid);
            }
            return result;
        }

        private static List<string> EnumerateFromRegistry()
        {
            var list = new List<string>();
            try
            {
                using (var classes = Registry.ClassesRoot.OpenSubKey("", false))
                {
                    if (classes == null) return list;
                    foreach (string name in classes.GetSubKeyNames())
                    {
                        if (name.StartsWith("CATIA.", StringComparison.OrdinalIgnoreCase) ||
                            name.StartsWith("Catia.", StringComparison.OrdinalIgnoreCase) ||
                            name.StartsWith("DELMIA.", StringComparison.OrdinalIgnoreCase))
                        {
                            if (name.Contains("Application"))
                            {
                                try
                                {
                                    using (var key = classes.OpenSubKey(name + "\\CLSID"))
                                    {
                                        if (key != null && key.GetValue("") != null)
                                            list.Add(name);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }
            }
            catch { }
            return list;
        }
    }
}
