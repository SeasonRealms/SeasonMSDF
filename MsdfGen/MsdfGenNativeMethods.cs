// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF.MsdfGen;

internal static class MsdfGenNativeMethods
{
#if WINDOWS
    internal const string NativeLibraryName = "msdfgen-ext";
#else
    internal const string NativeLibraryName = "msdfgen-ext";
#endif

    internal const int AbiVersion = 1;

    [DllImport(NativeLibraryName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int smg_get_abi_version();

    [DllImport(NativeLibraryName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern uint smg_sizeof_glyph_request();

    [DllImport(NativeLibraryName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern uint smg_sizeof_glyph_result();

    [DllImport(NativeLibraryName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern IntPtr smg_get_last_error();

    [DllImport(NativeLibraryName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern MsdfGenStatus smg_generate_glyph_mtsdf(
        ref NativeSmgGlyphRequest request,
        ref NativeSmgGlyphResult result);

    [DllImport(NativeLibraryName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void smg_free(IntPtr ptr);

    internal static string GetLastError()
        => smg_get_last_error() is var ptr && ptr != IntPtr.Zero
            ? Marshal.PtrToStringUTF8(ptr) ?? string.Empty
            : string.Empty;
}
