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

using DotNetDetour;
using System;

namespace MonoHook
{
    public unsafe abstract class CodePatcher
    {
        public bool isValid { get; protected set; }

        protected void* _pTarget, _pReplace, _pProxy;
        protected int _jmpCodeSize;
        protected byte[] _targetHeaderBackup;

        public CodePatcher(IntPtr target, IntPtr replace, IntPtr proxy, int jmpCodeSize)
        {
            _pTarget = target.ToPointer();
            _pReplace = replace.ToPointer();
            _pProxy = proxy.ToPointer();
            _jmpCodeSize = jmpCodeSize;
        }

        public void ApplyPatch()
        {
            BackupHeader();
            EnableAddrModifiable();
            PatchTargetMethod();
            PatchProxyMethod();
            FlushICache();
        }

        public void RemovePatch()
        {
            if (_targetHeaderBackup == null)
                return;

            EnableAddrModifiable();
            RestoreHeader();
            FlushICache();
        }

        protected void BackupHeader()
        {
            if (_targetHeaderBackup != null)
                return;

            uint requireSize = LDasm.SizeofMinNumByte(_pTarget, _jmpCodeSize);
            _targetHeaderBackup = new byte[requireSize];

            fixed (void* ptr = _targetHeaderBackup)
                HookUtils.MemCpy(ptr, _pTarget, _targetHeaderBackup.Length);
        }

        protected void RestoreHeader()
        {
            if (_targetHeaderBackup == null)
                return;

            HookUtils.MemCpy_Jit(_pTarget, _targetHeaderBackup);
        }

        protected void PatchTargetMethod()
        {
            byte[] buff = GenJmpCode(_pTarget, _pReplace);
            HookUtils.MemCpy_Jit(_pTarget, buff);
        }
        protected void PatchProxyMethod()
        {
            if (_pProxy == null)
                return;

            // copy target's code to proxy
            HookUtils.MemCpy_Jit(_pProxy, _targetHeaderBackup);

            // jmp to target's new position
            long jmpFrom = (long)_pProxy + _targetHeaderBackup.Length;
            long jmpTo = (long)_pTarget + _targetHeaderBackup.Length;

            byte[] buff = GenJmpCode((void*)jmpFrom, (void*)jmpTo);
            HookUtils.MemCpy_Jit((void*)jmpFrom, buff);
        }

        protected void FlushICache()
        {
            HookUtils.FlushICache(_pTarget, _targetHeaderBackup.Length);
            HookUtils.FlushICache(_pProxy, _targetHeaderBackup.Length * 2);
        }
        protected abstract byte[] GenJmpCode(void* jmpFrom, void* jmpTo);

#if ENABLE_HOOK_DEBUG
        protected string PrintAddrs()
        {
            if (IntPtr.Size == 4)
                return $"target:0x{(uint)_pTarget:x}, replace:0x{(uint)_pReplace:x}, proxy:0x{(uint)_pProxy:x}";
            else
                return $"target:0x{(ulong)_pTarget:x}, replace:0x{(ulong)_pReplace:x}, proxy:0x{(ulong)_pProxy:x}";
        }
#endif

        private void EnableAddrModifiable()
        {
            HookUtils.SetAddrFlagsToRWX(new IntPtr(_pTarget), _targetHeaderBackup.Length);
            HookUtils.SetAddrFlagsToRWX(new IntPtr(_pProxy), _targetHeaderBackup.Length + _jmpCodeSize);
        }
    }

    public unsafe class CodePatcher_x86 : CodePatcher
    {
        protected static readonly byte[] s_jmpCode = new byte[] // 5 bytes
        {
            0xE9, 0x00, 0x00, 0x00, 0x00,                     // jmp $val   ; $val = $dst - $src - 5
        };

        public CodePatcher_x86(IntPtr target, IntPtr replace, IntPtr proxy) : base(target, replace, proxy, s_jmpCode.Length)
        {
        }

        protected override unsafe byte[] GenJmpCode(void* jmpFrom, void* jmpTo)
        {
            byte[] ret = new byte[s_jmpCode.Length];
            int val = (int)jmpTo - (int)jmpFrom - 5;

            fixed (void* p = &ret[0])
            {
                byte* ptr = (byte*)p;
                *ptr = 0xE9;
                int* pOffset = (int*)(ptr + 1);
                *pOffset = val;
            }
            return ret;
        }
    }

    /// <summary>
    /// x64 jumps within 2 GB.
    /// </summary>
    public unsafe class CodePatcher_x64_near : CodePatcher_x86 // x64_near pathcer code is same to x86
    {
        public CodePatcher_x64_near(IntPtr target, IntPtr replace, IntPtr proxy) : base(target, replace, proxy)
        {
        }
    }

    /// <summary>
    /// x64 jumps beyond 2 GB.
    /// </summary>
    public unsafe class CodePatcher_x64_far : CodePatcher
    {
        protected static readonly byte[] s_jmpCode = new byte[] // 12 bytes
        {
            // Modifying rax is safe: functions overwrite it with their return value and do not use it for arguments.
            0x48, 0xB8, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,         // mov rax, <jmpTo>
            0x50,                                                               // push rax
            0xC3                                                                // ret
        };

        //protected static readonly byte[] s_jmpCode2 = new byte[] // 14 bytes
        //{
        //    0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,       // <jmpTo>
        //    0xFF, 0x25, 0xF2, 0xFF, 0xFF, 0xFF                    // jmp [rip - 0xe]
        //};

        public CodePatcher_x64_far(IntPtr target, IntPtr replace, IntPtr proxy) : base(target, replace, proxy, s_jmpCode.Length)
        {
        }
        protected override unsafe byte[] GenJmpCode(void* jmpFrom, void* jmpTo)
        {
            byte[] ret = new byte[s_jmpCode.Length];

            fixed (void* p = &ret[0])
            {
                byte* ptr = (byte*)p;
                *ptr++ = 0x48;
                *ptr++ = 0xB8;
                *(long*)ptr = (long)jmpTo;
                ptr += 8;
                *ptr++ = 0x50;
                *ptr++ = 0xC3;
            }
            return ret;
        }
    }

    public unsafe class CodePatcher_arm32_near : CodePatcher
    {
        private static readonly byte[] s_jmpCode = new byte[]    // 4 bytes
        {
            0x00, 0x00, 0x00, 0xEA,                         // B $val   ; $val = (($dst - $src) / 4 - 2) & 0x1FFFFFF
        };

        public CodePatcher_arm32_near(IntPtr target, IntPtr replace, IntPtr proxy) : base(target, replace, proxy, s_jmpCode.Length)
        {
            if (Math.Abs((long)target - (long)replace) >= ((1 << 25) - 1))
                throw new ArgumentException("address offset of target and replace must less than ((1 << 25) - 1)");

#if ENABLE_HOOK_DEBUG
            Debug.Log($"CodePatcher_arm32_near: {PrintAddrs()}");
#endif
        }

        protected override unsafe byte[] GenJmpCode(void* jmpFrom, void* jmpTo)
        {
            byte[] ret = new byte[s_jmpCode.Length];
            int val = ((int)jmpTo - (int)jmpFrom) / 4 - 2;

            fixed (void* p = &ret[0])
            {
                byte* ptr = (byte*)p;
                *ptr++ = (byte)val;
                *ptr++ = (byte)(val >> 8);
                *ptr++ = (byte)(val >> 16);
                *ptr++ = 0xEA;
            }
            return ret;
        }
    }

    public unsafe class CodePatcher_arm32_far : CodePatcher
    {
        private static readonly byte[] s_jmpCode = new byte[]    // 8 bytes
        {
            0x04, 0xF0, 0x1F, 0xE5,                         // LDR PC, [PC, #-4]
            0x00, 0x00, 0x00, 0x00,                         // $val
        };

        public CodePatcher_arm32_far(IntPtr target, IntPtr replace, IntPtr proxy) : base(target, replace, proxy, s_jmpCode.Length)
        {
            if (Math.Abs((long)target - (long)replace) < ((1 << 25) - 1))
                throw new ArgumentException("address offset of target and replace must larger than ((1 << 25) - 1), please use InstructionModifier_arm32_near instead");

#if ENABLE_HOOK_DEBUG
            Debug.Log($"CodePatcher_arm32_far: {PrintAddrs()}");
#endif
        }

        protected override unsafe byte[] GenJmpCode(void* jmpFrom, void* jmpTo)
        {
            byte[] ret = new byte[s_jmpCode.Length];

            fixed (void* p = &ret[0])
            {
                uint* ptr = (uint*)p;
                *ptr++ = 0xE51FF004;
                *ptr = (uint)jmpTo;
            }
            return ret;
        }
    }

    /// <summary>
    /// ARM64 jumps within +/-128 MB.
    /// </summary>
    public unsafe class CodePatcher_arm64_near : CodePatcher
    {
        private static readonly byte[] s_jmpCode = new byte[]    // 4 bytes
        {
            /*
             * from 0x14 to 0x17 is B opcode
             * offset bits is 26
             * https://developer.arm.com/documentation/ddi0596/2021-09/Base-Instructions/B--Branch-
             */
            0x00, 0x00, 0x00, 0x14,                         //  B $val   ; $val = (($dst - $src)/4) & 7FFFFFF
        };

        /// <summary>
        /// The B instruction uses a signed imm26 in units of 4 bytes, covering -128 MB to +128 MB - 4.
        /// </summary>
        public const long MaxJmpOffset = (1L << 27) - 4;

        public CodePatcher_arm64_near(IntPtr target, IntPtr replace, IntPtr proxy) : base(target, replace, proxy, s_jmpCode.Length)
        {
            if (Math.Abs((long)target - (long)replace) > MaxJmpOffset)
                throw new ArgumentException("address offset of target and replace must not exceed +/-128MB, please use CodePatcher_arm64_far instead");

            // The jump from the end of proxy back to target is also limited by the range of the B instruction.
            if (proxy != IntPtr.Zero && Math.Abs((long)target - (long)proxy) > MaxJmpOffset)
                throw new ArgumentException("address offset of target and proxy must not exceed +/-128MB, please use CodePatcher_arm64_far instead");

#if ENABLE_HOOK_DEBUG
            Debug.Log($"CodePatcher_arm64: {PrintAddrs()}");
#endif
        }

        protected override unsafe byte[] GenJmpCode(void* jmpFrom, void* jmpTo)
        {
            byte[] ret = new byte[s_jmpCode.Length];
            int val = (int)((long)jmpTo - (long)jmpFrom) / 4;

            fixed (void* p = &ret[0])
            {
                byte* ptr = (byte*)p;
                *ptr++ = (byte)val;
                *ptr++ = (byte)(val >> 8);
                *ptr++ = (byte)(val >> 16);

                byte last = (byte)(val >> 24);
                last &= 0b11;
                last |= 0x14;

                *ptr = last;
            }
            return ret;
        }
    }

    /// <summary>
    /// ARM64 jumps beyond +/-128 MB.
    /// Overwrites the first four target instructions and copies them unchanged to proxy. Reject the hook if they use PC-relative addressing or branches.
    /// </summary>
    public unsafe class CodePatcher_arm64_far : CodePatcher
    {
        private static readonly byte[] s_jmpCode = new byte[]    // 16 bytes
        {
            /*
             * LDR(literal): https://developer.arm.com/documentation/ddi0596/2021-09/Base-Instructions/LDR--literal---Load-Register--literal--
             * BR: https://developer.arm.com/documentation/ddi0596/2021-09/Base-Instructions/BR--Branch-to-Register-
             * AAPCS64 defines X16/X17 (IP0/IP1) as inter-procedure scratch registers. Veneers may overwrite them at function entry, so they are safe for jump stubs.
             */
            0x50, 0x00, 0x00, 0x58,                         // LDR X16, #8
            0x00, 0x02, 0x1F, 0xD6,                         // BR X16
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00  // $dst
        };

        private readonly int _scratchReg;

        public CodePatcher_arm64_far(IntPtr target, IntPtr replace, IntPtr proxy) : base(target, replace, proxy, s_jmpCode.Length)
        {
            int insCount = s_jmpCode.Length / 4;
            uint* ins = (uint*)_pTarget;

            // Without proxy, overwritten instructions are not executed again. The function must be at least 16 bytes long; X16 may be overwritten at entry.
            if (proxy == IntPtr.Zero)
            {
                for (int i = 0; i < insCount - 1; i++)
                {
                    if (IsFunctionEnd(ins[i]))
                        throw new ArgumentException($"can not hook target 0x{(long)target:x}: instruction {i} (0x{ins[i]:X8}) ends the function, it is shorter than {s_jmpCode.Length} bytes");
                }
                _scratchReg = 16;
#if ENABLE_HOOK_DEBUG
                Debug.Log($"CodePatcher_arm64_far: {PrintAddrs()}, scratch: X{_scratchReg}");
#endif
                return;
            }

            for (int i = 0; i < insCount; i++)
            {
                if (IsPcRelativeOrBranch(ins[i]))
                    throw new ArgumentException($"can not hook target 0x{(long)target:x}: instruction {i} (0x{ins[i]:X8}) is pc-relative or a branch, can not be relocated");
            }

            // Returning from proxy to target overwrites a scratch register. Choose whichever of X16/X17 is no longer needed after the copied instructions.
            if (IsDeadAfter(ins, insCount, 16))
                _scratchReg = 16;
            else if (IsDeadAfter(ins, insCount, 17))
                _scratchReg = 17;
            else
                throw new ArgumentException($"can not hook target 0x{(long)target:x}: X16 and X17 may both be live after the first {insCount} instructions " +
                    $"({ins[0]:X8} {ins[1]:X8} {ins[2]:X8} {ins[3]:X8})");

            // Proxy needs 32 bytes (four copied instructions plus the return jump). RET in its first seven instructions means it is too short and would overwrite the next function.
            uint* proxyIns = (uint*)_pProxy;
            for (int i = 0; i < s_jmpCode.Length * 2 / 4 - 1; i++)
            {
                if ((proxyIns[i] & 0xFFFFFC1F) == 0xD65F0000) // RET Xn
                    throw new ArgumentException($"proxy method at 0x{(long)proxy:x} is too short for arm64 far jump (need {s_jmpCode.Length * 2} bytes), please fill some dummy code inside");
            }

#if ENABLE_HOOK_DEBUG
            Debug.Log($"CodePatcher_arm64_far: {PrintAddrs()}, scratch: X{_scratchReg}");
#endif
        }

        protected override unsafe byte[] GenJmpCode(void* jmpFrom, void* jmpTo)
        {
            byte[] ret = new byte[s_jmpCode.Length];

            fixed (void* p = &ret[0])
            {
                uint* ptr = (uint*)p;
                *ptr++ = 0x58000040u | (uint)_scratchReg;           // LDR Xn, #8
                *ptr++ = 0xD61F0000u | ((uint)_scratchReg << 5);    // BR Xn
                *(long*)ptr = (long)jmpTo;
            }
            return ret;
        }

        private static bool IsPcRelativeOrBranch(uint ins)
        {
            return (ins & 0x1F000000) == 0x10000000     // ADR / ADRP
                || (ins & 0x7C000000) == 0x14000000     // B / BL
                || (ins & 0xFF000000) == 0x54000000     // B.cond
                || (ins & 0x7E000000) == 0x34000000     // CBZ / CBNZ
                || (ins & 0x7E000000) == 0x36000000     // TBZ / TBNZ
                || (ins & 0x3B000000) == 0x18000000     // LDR / LDRSW / PRFM (literal)
                || (ins & 0xFE000000) == 0xD6000000;    // Register branches such as BR, BLR, and RET.
        }

        private static bool IsFunctionEnd(uint ins)
        {
            return (ins & 0xFFFFFC1F) == 0xD65F0000     // RET
                || (ins & 0xFFFFFC1F) == 0xD61F0000     // BR
                || (ins & 0xFC000000) == 0x14000000;    // B
        }

        /// <summary>
        /// Conservatively treats a field as a register use whenever a possible register field equals reg.
        /// </summary>
        private static bool MayUseReg(uint ins, int reg)
        {
            uint r = (uint)reg;
            return (ins & 0x1F) == r || ((ins >> 5) & 0x1F) == r || ((ins >> 10) & 0x1F) == r || ((ins >> 16) & 0x1F) == r;
        }

        /// <summary>
        /// Determines whether reg is no longer needed after executing the first count instructions:
        /// 1. None of these instructions accesses it: X16/X17 have no valid incoming value at function entry (AAPCS64 permits veneers to overwrite them).
        /// 2. Its last access reads it as an add/sub/mov source: Mono uses IP0/IP1 only as scratch registers within a single IR instruction.
        ///    For example, a large-stack-frame prologue: movz x16, #size; sub x17, sp, x16; mov sp, x17.
        /// Conservatively treats other instructions as possible uses, without distinguishing reads from writes.
        /// </summary>
        private static bool IsDeadAfter(uint* ins, int count, int reg)
        {
            uint r = (uint)reg;
            for (int i = count - 1; i >= 0; i--)
            {
                uint x = ins[i];
                if (!MayUseReg(x, reg))
                    continue;

                bool addSubImm = (x & 0x1F000000) == 0x11000000;                // ADD/SUB (immediate), including mov sp, xN.
                bool addSubLogicReg = (x & 0x1F000000) == 0x0B000000             // ADD/SUB (shifted / extended register)
                                   || (x & 0x1F000000) == 0x0A000000;            // AND/ORR/EOR (shifted register), including mov xd, xm.
                if (!addSubImm && !addSubLogicReg)
                    return false;

                if ((x & 0x1F) == r)                                            // Rd is overwritten; its value may be used later.
                    return false;
                if (((x >> 5) & 0x1F) == r || (addSubLogicReg && ((x >> 16) & 0x1F) == r))
                    return true;                                                // Rn / Rm is read as a source operand.
                // A matching immediate field is not a register access. Continue scanning backward.
            }
            return true;
        }
    }
}
