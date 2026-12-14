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

namespace HybridCLR
{
    /// <summary>
    /// Mirrors hybridclr::RuntimeOptionId in RuntimeConfig.h. Keep values in sync.
    /// </summary>
    public enum RuntimeOptionId
    {
        /// <summary>Main-thread interpreter object stack initial size.</summary>
        InterpreterObjectStackSizeMain = 1,
        /// <summary>Worker-thread interpreter object stack initial size.</summary>
        InterpreterObjectStackSizeWorker = 2,
        /// <summary>Interpreter object stack max / reserve upper bound.</summary>
        InterpreterObjectStackMax = 3,
        /// <summary>Main-thread interpreter frame stack initial size.</summary>
        InterpreterFrameStackSizeMain = 4,
        /// <summary>Worker-thread interpreter frame stack initial size.</summary>
        InterpreterFrameStackSizeWorker = 5,
        /// <summary>Interpreter frame stack max / reserve upper bound.</summary>
        InterpreterFrameStackMax = 6,
        /// <summary>Main-thread interpreter exception flow initial size.</summary>
        InterpreterExceptionFlowSizeMain = 7,
        /// <summary>Worker-thread interpreter exception flow initial size.</summary>
        InterpreterExceptionFlowSizeWorker = 8,
        /// <summary>Interpreter exception flow max / reserve upper bound.</summary>
        InterpreterExceptionFlowMax = 9,
    }
}
