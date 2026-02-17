using System;
using System.Reflection;
using System.Runtime.InteropServices;
using ComTypes = System.Runtime.InteropServices.ComTypes;

namespace CATIAAutomation.Core.CATIA
{
    /// <summary>
    /// Helper para acesso late-binding a objetos COM via IDispatch.
    /// Evita falhas do dynamic com GetITypeInfoFromIDispatch (E_FAIL).
    /// </summary>
    public static class ComHelper
    {
        private const int LOCALE_SYSTEM_DEFAULT = 0x800;
        private const int DISP_E_MEMBERNOTFOUND = unchecked((int)0x80020003);

        /// <summary>
        /// Obtém propriedade de um objeto COM por nome.
        /// </summary>
        public static object GetProperty(object comObj, string propertyName)
        {
            if (comObj == null || string.IsNullOrEmpty(propertyName))
                return null;

            IDispatch dispatch = comObj as IDispatch;
            if (dispatch == null)
            {
                dispatch = Marshal.GetObjectForIUnknown(Marshal.GetIUnknownForObject(comObj)) as IDispatch;
                if (dispatch == null)
                    return null;
            }

            try
            {
                Guid guid = Guid.Empty;
                int dispId;
                string[] names = { propertyName };
                int hr = dispatch.GetIDsOfNames(ref guid, names, 1, LOCALE_SYSTEM_DEFAULT, out dispId);
                if (hr != 0 || dispId == -1)
                    return null;

                ComTypes.DISPPARAMS dispParams = default;
                ComTypes.EXCEPINFO excepInfo = default;
                object result = null;
                IntPtr[] argErr = new IntPtr[1];

                hr = dispatch.Invoke(dispId, ref guid, (uint)LOCALE_SYSTEM_DEFAULT,
                    (int)INVOKEKIND.INVOKE_PROPERTYGET, ref dispParams, out result, ref excepInfo, argErr);

                return hr == 0 ? result : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Define propriedade de um objeto COM por nome.
        /// </summary>
        public static bool SetProperty(object comObj, string propertyName, object value)
        {
            if (comObj == null || string.IsNullOrEmpty(propertyName))
                return false;

            IDispatch dispatch = comObj as IDispatch;
            if (dispatch == null)
            {
                dispatch = Marshal.GetObjectForIUnknown(Marshal.GetIUnknownForObject(comObj)) as IDispatch;
                if (dispatch == null)
                    return false;
            }

            try
            {
                Guid guid = Guid.Empty;
                int dispId;
                string[] names = { propertyName };
                int hr = dispatch.GetIDsOfNames(ref guid, names, 1, LOCALE_SYSTEM_DEFAULT, out dispId);
                if (hr != 0 || dispId == -1)
                    return false;

                ComTypes.DISPPARAMS dispParams = default;
                dispParams.cArgs = 1;
                IntPtr pVar = Marshal.AllocCoTaskMem(16);
                try
                {
                    Marshal.GetNativeVariantForObject(value, pVar);
                    dispParams.rgvarg = pVar;
                    ComTypes.EXCEPINFO excepInfo = default;
                    object result = null;
                    IntPtr[] argErr = new IntPtr[1];
                    hr = dispatch.Invoke(dispId, ref guid, (uint)LOCALE_SYSTEM_DEFAULT,
                        (int)INVOKEKIND.INVOKE_PROPERTYPUT, ref dispParams, out result, ref excepInfo, argErr);
                    return hr == 0;
                }
                finally
                {
                    Marshal.FreeCoTaskMem(pVar);
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Invoca método de um objeto COM por nome, sem parâmetros.
        /// </summary>
        public static object InvokeMethod(object comObj, string methodName)
        {
            return InvokeMethod(comObj, methodName, null);
        }

        /// <summary>
        /// Invoca método de um objeto COM por nome, com parâmetros.
        /// </summary>
        public static object InvokeMethod(object comObj, string methodName, object[] args)
        {
            if (comObj == null || string.IsNullOrEmpty(methodName))
                return null;

            IDispatch dispatch = comObj as IDispatch;
            if (dispatch == null)
            {
                dispatch = Marshal.GetObjectForIUnknown(Marshal.GetIUnknownForObject(comObj)) as IDispatch;
                if (dispatch == null)
                    return null;
            }

            try
            {
                Guid guid = Guid.Empty;
                int dispId;
                string[] names = { methodName };
                int hr = dispatch.GetIDsOfNames(ref guid, names, 1, LOCALE_SYSTEM_DEFAULT, out dispId);
                if (hr != 0 || dispId == -1)
                    return null;

                ComTypes.DISPPARAMS dispParams = default;
                ComTypes.EXCEPINFO excepInfo = default;
                object result = null;
                IntPtr[] argErr = new IntPtr[1];

                if (args != null && args.Length > 0)
                {
                    int argCount = args.Length;
                    dispParams.cArgs = argCount;
                    dispParams.cNamedArgs = 0;
                    int variantSize = 16;
                    int allocSize = variantSize * argCount;
                    dispParams.rgvarg = Marshal.AllocCoTaskMem(allocSize);
                    try
                    {
                        for (int i = 0; i < args.Length; i++)
                        {
                            int reverseIndex = args.Length - 1 - i;
                            IntPtr dest = IntPtr.Add(dispParams.rgvarg, i * variantSize);
                            Marshal.GetNativeVariantForObject(args[reverseIndex], dest);
                        }
                        hr = dispatch.Invoke(dispId, ref guid, (uint)LOCALE_SYSTEM_DEFAULT,
                            (int)INVOKEKIND.INVOKE_FUNC, ref dispParams, out result, ref excepInfo, argErr);
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(dispParams.rgvarg);
                    }
                }
                else
                {
                    hr = dispatch.Invoke(dispId, ref guid, (uint)LOCALE_SYSTEM_DEFAULT,
                        (int)INVOKEKIND.INVOKE_FUNC, ref dispParams, out result, ref excepInfo, argErr);
                }

                return hr == 0 ? result : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Obtém item de coleção por índice (1-based, estilo COM). Tenta Reflection se IDispatch falhar.
        /// </summary>
        public static object GetItem(object collection, int index)
        {
            object item = InvokeMethod(collection, "Item", new object[] { index });
            if (item != null) return item;
            if (collection == null) return null;
            try
            {
                return collection.GetType().InvokeMember("Item", BindingFlags.InvokeMethod | BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, collection, new object[] { index });
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Obtém Count de uma coleção COM.
        /// </summary>
        public static int GetCount(object collection)
        {
            object count = GetProperty(collection, "Count");
            if (count == null && collection != null)
            {
                try { count = collection.GetType().InvokeMember("Count", BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, collection, null); } catch { }
            }
            return count != null ? Convert.ToInt32(count) : 0;
        }

        /// <summary>
        /// Obtém propriedade por nome; se falhar via IDispatch, tenta Reflection (útil para RCW do CATIA).
        /// </summary>
        public static object GetPropertyWithReflectionFallback(object comObj, string propertyName)
        {
            object v = GetProperty(comObj, propertyName);
            if (v != null) return v;
            if (comObj == null || string.IsNullOrEmpty(propertyName)) return null;
            try
            {
                return comObj.GetType().InvokeMember(propertyName, BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, comObj, null);
            }
            catch
            {
                return null;
            }
        }

        [ComImport]
        [Guid("00020400-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
        private interface IDispatch
        {
            [PreserveSig]
            int GetTypeInfoCount(out int count);

            [PreserveSig]
            int GetTypeInfo(int iTInfo, int lcid, out ComTypes.ITypeInfo ppTInfo);

            [PreserveSig]
            int GetIDsOfNames(ref Guid riid, [MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr)] string[] rgszNames, int cNames, int lcid, out int rgDispId);

            [PreserveSig]
            int Invoke(int dispIdMember, ref Guid riid, uint lcid, int wFlags, ref ComTypes.DISPPARAMS pDispParams, out object pVarResult, ref ComTypes.EXCEPINFO pExcepInfo, IntPtr[] puArgErr);
        }

        private enum INVOKEKIND
        {
            INVOKE_FUNC = 1,
            INVOKE_PROPERTYGET = 2,
            INVOKE_PROPERTYPUT = 4,
            INVOKE_PROPERTYPUTREF = 8
        }
    }
}
