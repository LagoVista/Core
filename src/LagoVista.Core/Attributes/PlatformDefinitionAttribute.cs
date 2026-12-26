using System;

namespace LagoVista.Core.Attributes
{
    /// <summary>
    /// Identifies a platform-owned definition shared for server-side execution.
    /// Does not grant client read access, modification rights, or access to credentials.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
    public sealed class PlatformDefinitionAttribute : Attribute
    {
    }
}
