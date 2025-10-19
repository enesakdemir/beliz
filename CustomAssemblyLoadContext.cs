using System.Reflection;
using System.Runtime.Loader;

namespace DersProgramiMVC
{
    public class CustomAssemblyLoadContext : AssemblyLoadContext
    {
        public IntPtr LoadUnmanagedLibrary(string absolutePath)
        {
            return base.LoadUnmanagedDll(absolutePath);
        }

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            return null;
        }
    }
} 