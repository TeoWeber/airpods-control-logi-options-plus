namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Runtime.InteropServices;

    // What the plugin needs from CoreAudio, so that the tests can replace it with a simulated Mac.
    internal interface IAudio
    {
        UInt32[] Devices();
        Boolean HasOutput(UInt32 id);
        Boolean Has(UInt32 id, String selector, UInt32 scope);
        UInt32? Read(UInt32 id, String selector, UInt32 scope);
        (UInt32 First, UInt32 Second)? ReadPair(UInt32 id, String selector, UInt32 scope);
        Boolean Write(UInt32 id, String selector, UInt32 scope, UInt32 value);
    }

    // Minimal access to CoreAudio device properties.
    internal sealed class CoreAudio : IAudio
    {
        private const String Lib = "/System/Library/Frameworks/CoreAudio.framework/CoreAudio";

        public const UInt32 SystemObject = 1;
        public static readonly UInt32 ScopeGlobal = Code("glob");
        public static readonly UInt32 ScopeInput = Code("inpt");

        [StructLayout(LayoutKind.Sequential)]
        private struct Address
        {
            public UInt32 Selector;
            public UInt32 Scope;
            public UInt32 Element;
        }

        [DllImport(Lib)]
        private static extern Byte AudioObjectHasProperty(UInt32 id, ref Address address);

        [DllImport(Lib)]
        private static extern Int32 AudioObjectGetPropertyDataSize(UInt32 id, ref Address address, UInt32 qualifierSize, IntPtr qualifier, out UInt32 size);

        [DllImport(Lib)]
        private static extern Int32 AudioObjectGetPropertyData(UInt32 id, ref Address address, UInt32 qualifierSize, IntPtr qualifier, ref UInt32 size, [Out] UInt32[] data);

        [DllImport(Lib)]
        private static extern Int32 AudioObjectSetPropertyData(UInt32 id, ref Address address, UInt32 qualifierSize, IntPtr qualifier, UInt32 size, ref UInt32 data);

        public static UInt32 Code(String s) => ((UInt32)s[0] << 24) | ((UInt32)s[1] << 16) | ((UInt32)s[2] << 8) | s[3];

        public Boolean Has(UInt32 id, String selector, UInt32 scope)
        {
            var a = Make(selector, scope);
            return AudioObjectHasProperty(id, ref a) != 0;
        }

        public UInt32? Read(UInt32 id, String selector, UInt32 scope)
        {
            if (!Has(id, selector, scope))
            {
                return null;
            }
            var a = Make(selector, scope);
            var data = new UInt32[1];
            UInt32 size = 4;
            return AudioObjectGetPropertyData(id, ref a, 0, IntPtr.Zero, ref size, data) == 0 && size == 4 ? data[0] : null;
        }

        // Reads a property made of two values.
        public (UInt32 First, UInt32 Second)? ReadPair(UInt32 id, String selector, UInt32 scope)
        {
            if (!Has(id, selector, scope))
            {
                return null;
            }
            var a = Make(selector, scope);
            var data = new UInt32[2];
            UInt32 size = 8;
            return AudioObjectGetPropertyData(id, ref a, 0, IntPtr.Zero, ref size, data) == 0 && size == 8 ? (data[0], data[1]) : null;
        }

        public Boolean Write(UInt32 id, String selector, UInt32 scope, UInt32 value)
        {
            if (!Has(id, selector, scope))
            {
                return false;
            }
            var a = Make(selector, scope);
            return AudioObjectSetPropertyData(id, ref a, 0, IntPtr.Zero, 4, ref value) == 0;
        }

        public Boolean HasOutput(UInt32 id)
        {
            var a = Make("stm#", Code("outp"));
            return AudioObjectGetPropertyDataSize(id, ref a, 0, IntPtr.Zero, out var size) == 0 && size > 0;
        }

        public UInt32[] Devices()
        {
            var a = Make("dev#", ScopeGlobal);
            if (AudioObjectGetPropertyDataSize(SystemObject, ref a, 0, IntPtr.Zero, out var size) != 0 || size < 4)
            {
                return Array.Empty<UInt32>();
            }
            var ids = new UInt32[size / 4];
            if (AudioObjectGetPropertyData(SystemObject, ref a, 0, IntPtr.Zero, ref size, ids) != 0)
            {
                return Array.Empty<UInt32>();
            }
            Array.Resize(ref ids, (Int32)(size / 4));
            return ids;
        }

        private static Address Make(String selector, UInt32 scope) => new() { Selector = Code(selector), Scope = scope, Element = 0 };
    }
}
