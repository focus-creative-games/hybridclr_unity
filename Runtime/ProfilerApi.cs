// Copyright 2026 Code Philosophy
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine.Scripting;

namespace HybridCLR
{
    public enum ProfilerDomain : byte
    {
        MetadataLoad = 0,
        MetadataRuntime = 1,
        InterpTransform = 2,
        InterpMethodInfo = 3,
        InterpCache = 4,
        MachineState = 6,
        Misc = 8,
    }

    public enum ProfilerCounterKind : byte
    {
        Gauge = 0,
        MonotonicBytes = 1,
        MonotonicCount = 2,
        TimingNs = 3,
        TimingCount = 4,
    }

    /// <summary>Stable counter ids — append only. Must match profiler/ProfilerCounters.h.</summary>
    public enum ProfilerCounterId : ushort
    {
        PeImageBytes = 10,
        ImageCount = 11,
        DecodeTableApproxBytes = 12,
        LoadImageTimeNs = 13,
        LoadImageCount = 14,
        PdbBytes = 15,

        MetadataMallocBytes = 20,
        Il2CppTypePoolCount = 21,
        Il2CppArrayTypePoolCount = 22,
        ArgIdxsPoolEntries = 23,
        ArgIdxsPoolBytes = 24,
        GetPooledIl2CppTypeCount = 25,
        Il2CppTypePrimitiveHit = 26,
        Il2CppTypePoolCacheHit = 27,
        Il2CppTypeUncachedAlloc = 28,

        TransformTimeNs = 30,
        TransformCount = 31,
        ArenaAllocBytes = 37,
        ArenaAllocCount = 38,

        ImiLiveCount = 40,
        ImiLiveCodeBytes = 41,
        ImiLiveSlabBytes = 42,
        ImiPublishCount = 43,



        MachineStateCount = 70,
        MachineStateBytes = 71,
        LocallocBytes = 72,

        HotfixCount = 80,
        HotfixInvalidateMethods = 81,

        OtherBytes = 90,
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ProfilerCounterValue
    {
        public long Value;
        public long Aux;
        public ushort Id;
        public byte Domain;
        public byte Kind;
    }

    /// <summary>
    /// HybridCLR-owned memory/timing counters. Compile-gated by HYBRIDCLR_INTERNAL_PROFILER (no runtime SetEnabled).
    /// Measures HybridCLR subsets only — not a substitute for Unity Memory Profiler.
    /// </summary>
    [Preserve]
    public static class ProfilerApi
    {
#if UNITY_EDITOR
        public static bool IsSupported() => false;

        public static void ResetAll() { }

        public static int GetCounterCount() => 0;

        public static ProfilerCounterValue[] CaptureSnapshot(bool scanLive)
        {
            _ = scanLive;
            return Array.Empty<ProfilerCounterValue>();
        }

        public static long GetCounter(ProfilerCounterId id)
        {
            _ = id;
            return 0;
        }

        public static long GetCounterAux(ProfilerCounterId id)
        {
            _ = id;
            return 0;
        }

        public static long GetTimingExclusive(ProfilerCounterId id)
        {
            _ = id;
            return 0;
        }

        public static string CaptureSnapshotJson(bool scanLive)
        {
            _ = scanLive;
            return "{}";
        }
#else
        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern bool IsSupported();

        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern void ResetAll();

        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern int GetCounterCount();

        [MethodImpl(MethodImplOptions.InternalCall)]
        private static extern void FillSnapshot(ProfilerCounterValue[] buffer, bool scanLive);

        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern long GetCounter(ProfilerCounterId id);

        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern long GetCounterAux(ProfilerCounterId id);

        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern long GetTimingExclusive(ProfilerCounterId id);

        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern string CaptureSnapshotJson(bool scanLive);

        public static ProfilerCounterValue[] CaptureSnapshot(bool scanLive)
        {
            int n = GetCounterCount();
            if (n <= 0)
                return Array.Empty<ProfilerCounterValue>();
            var buf = new ProfilerCounterValue[n];
            FillSnapshot(buf, scanLive);
            return buf;
        }
#endif

        public static long GetImiLiveSlabBytes() => GetCounter(ProfilerCounterId.ImiLiveSlabBytes);
        public static long GetPeImageBytes() => GetCounter(ProfilerCounterId.PeImageBytes);

        /// <summary>One-line diagnostic summary.</summary>
        public static string FormatSummary(bool scanLive = false)
        {
            if (!IsSupported())
                return "[HybridCLR.Profiler] unsupported (HYBRIDCLR_INTERNAL_PROFILER=0 or Editor)";

            _ = CaptureSnapshot(scanLive);
            var sb = new StringBuilder(256);
            sb.Append("[HybridCLR.Profiler] ImiLiveSlab=");
            sb.Append(GetImiLiveSlabBytes());
            sb.Append(" Pe=");
            sb.Append(GetPeImageBytes());
            sb.Append(" ImiLive=");
            sb.Append(GetCounter(ProfilerCounterId.ImiLiveCount));
            sb.Append(" TransformNs=");
            sb.Append(GetCounter(ProfilerCounterId.TransformTimeNs));
            sb.Append("(excl=");
            sb.Append(GetTimingExclusive(ProfilerCounterId.TransformTimeNs));
            sb.Append(")/");
            sb.Append(GetCounter(ProfilerCounterId.TransformCount));
            return sb.ToString();
        }
    }
}
