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
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

namespace HybridCLR
{
    [Preserve]
    public static class RuntimeApi
    {
        /// <summary>
        /// load supplementary metadata assembly
        /// </summary>
        /// <param name="dllBytes"></param>
        /// <returns></returns>
        /// <exception cref="NotSupportedException"></exception>
#if UNITY_EDITOR
        public static unsafe LoadImageErrorCode LoadMetadataForAOTAssembly(byte[] dllBytes, HomologousImageMode mode)
        {
            return LoadImageErrorCode.OK;
        }
#else
        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern LoadImageErrorCode LoadMetadataForAOTAssembly(byte[] dllBytes, HomologousImageMode mode);
#endif

        /// <summary>
        /// prejit method to avoid the jit cost of first time running
        /// </summary>
        /// <param name="method"></param>
        /// <returns>return true if method is jited, return false if method can't be jited </returns>
        ///
#if UNITY_EDITOR
        public static bool PreJitMethod(MethodInfo method)
        {
            return false;
        }
#else
        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern bool PreJitMethod(MethodInfo method);
#endif

        /// <summary>
        /// prejit all methods of class to avoid the jit cost of first time running
        /// </summary>
        /// <param name="type"></param>
        /// <returns>return true if class is jited, return false if class can't be jited </returns>
#if UNITY_EDITOR
        public static bool PreJitClass(Type type)
        {
            return false;
        }
#else
        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern bool PreJitClass(Type type);
#endif

        /// <summary>Gets the main-thread interpreter object stack initial size.</summary>
        public static int GetInterpreterThreadObjectStackSize() => GetInterpreterObjectStackSizeMain();

        /// <summary>Sets both main-thread and worker-thread interpreter object stack initial sizes.</summary>
        public static void SetInterpreterThreadObjectStackSize(int size)
        {
            if (size > GetInterpreterObjectStackMax())
                SetInterpreterObjectStackMax(size);
            SetInterpreterObjectStackSizeMain(size);
            SetInterpreterObjectStackSizeWorker(size);
        }

        /// <summary>Gets the main-thread interpreter frame stack initial size.</summary>
        public static int GetInterpreterThreadFrameStackSize() => GetInterpreterFrameStackSizeMain();

        /// <summary>Sets both main-thread and worker-thread interpreter frame stack initial sizes.</summary>
        public static void SetInterpreterThreadFrameStackSize(int size)
        {
            if (size > GetInterpreterFrameStackMax())
                SetInterpreterFrameStackMax(size);
            SetInterpreterFrameStackSizeMain(size);
            SetInterpreterFrameStackSizeWorker(size);
        }

        /// <summary>
        /// Main-thread interpreter object-stack initial size (slot count; size*8 is approximate bytes).
        /// </summary>
        public static int GetInterpreterObjectStackSizeMain()
        {
            return GetRuntimeOption(RuntimeOptionId.InterpreterObjectStackSizeMain);
        }

        public static void SetInterpreterObjectStackSizeMain(int size)
        {
            SetRuntimeOption(RuntimeOptionId.InterpreterObjectStackSizeMain, size);
        }

        /// <summary>
        /// Worker-thread interpreter object-stack initial size (slot count).
        /// </summary>
        public static int GetInterpreterObjectStackSizeWorker()
        {
            return GetRuntimeOption(RuntimeOptionId.InterpreterObjectStackSizeWorker);
        }

        public static void SetInterpreterObjectStackSizeWorker(int size)
        {
            SetRuntimeOption(RuntimeOptionId.InterpreterObjectStackSizeWorker, size);
        }

        /// <summary>
        /// Interpreter object-stack maximum size / reserve upper bound (slot count).
        /// </summary>
        public static int GetInterpreterObjectStackMax()
        {
            return GetRuntimeOption(RuntimeOptionId.InterpreterObjectStackMax);
        }

        public static void SetInterpreterObjectStackMax(int size)
        {
            SetRuntimeOption(RuntimeOptionId.InterpreterObjectStackMax, size);
        }

        /// <summary>
        /// Main-thread interpreter frame-stack initial size (frame count).
        /// </summary>
        public static int GetInterpreterFrameStackSizeMain()
        {
            return GetRuntimeOption(RuntimeOptionId.InterpreterFrameStackSizeMain);
        }

        public static void SetInterpreterFrameStackSizeMain(int size)
        {
            SetRuntimeOption(RuntimeOptionId.InterpreterFrameStackSizeMain, size);
        }

        /// <summary>
        /// Worker-thread interpreter frame-stack initial size (frame count).
        /// </summary>
        public static int GetInterpreterFrameStackSizeWorker()
        {
            return GetRuntimeOption(RuntimeOptionId.InterpreterFrameStackSizeWorker);
        }

        public static void SetInterpreterFrameStackSizeWorker(int size)
        {
            SetRuntimeOption(RuntimeOptionId.InterpreterFrameStackSizeWorker, size);
        }

        /// <summary>
        /// Interpreter frame-stack maximum size / reserve upper bound (frame count).
        /// </summary>
        public static int GetInterpreterFrameStackMax()
        {
            return GetRuntimeOption(RuntimeOptionId.InterpreterFrameStackMax);
        }

        public static void SetInterpreterFrameStackMax(int size)
        {
            SetRuntimeOption(RuntimeOptionId.InterpreterFrameStackMax, size);
        }

        /// <summary>
        /// Main-thread interpreter exception-flow initial size.
        /// </summary>
        public static int GetInterpreterExceptionFlowSizeMain()
        {
            return GetRuntimeOption(RuntimeOptionId.InterpreterExceptionFlowSizeMain);
        }

        public static void SetInterpreterExceptionFlowSizeMain(int size)
        {
            SetRuntimeOption(RuntimeOptionId.InterpreterExceptionFlowSizeMain, size);
        }

        /// <summary>
        /// Worker-thread interpreter exception-flow initial size.
        /// </summary>
        public static int GetInterpreterExceptionFlowSizeWorker()
        {
            return GetRuntimeOption(RuntimeOptionId.InterpreterExceptionFlowSizeWorker);
        }

        public static void SetInterpreterExceptionFlowSizeWorker(int size)
        {
            SetRuntimeOption(RuntimeOptionId.InterpreterExceptionFlowSizeWorker, size);
        }

        /// <summary>
        /// Interpreter exception-flow maximum size / reserve upper bound.
        /// </summary>
        public static int GetInterpreterExceptionFlowMax()
        {
            return GetRuntimeOption(RuntimeOptionId.InterpreterExceptionFlowMax);
        }

        public static void SetInterpreterExceptionFlowMax(int size)
        {
            SetRuntimeOption(RuntimeOptionId.InterpreterExceptionFlowMax, size);
        }

#if UNITY_EDITOR

        private static readonly Dictionary<RuntimeOptionId, int> s_runtimeOptions = new Dictionary<RuntimeOptionId, int>();

        /// <summary>
        /// set runtime option value
        /// </summary>
        /// <param name="optionId"></param>
        /// <param name="value"></param>
        public static void SetRuntimeOption(RuntimeOptionId optionId, int value)
        {
            s_runtimeOptions[optionId] = value;
        }
#else
        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern void SetRuntimeOption(RuntimeOptionId optionId, int value);
#endif

        /// <summary>
        /// get runtime option value
        /// </summary>
        /// <param name="optionId"></param>
        /// <returns></returns>
#if UNITY_EDITOR
        public static int GetRuntimeOption(RuntimeOptionId optionId)
        {
            if (s_runtimeOptions.TryGetValue(optionId, out var value))
            {
                return value;
            }
            return 0;
        }
#else
        [MethodImpl(MethodImplOptions.InternalCall)]
        public static extern int GetRuntimeOption(RuntimeOptionId optionId);
#endif
    }
}
