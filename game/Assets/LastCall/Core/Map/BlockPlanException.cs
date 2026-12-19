using System;

namespace LastCall.Core.Map
{
    /// <summary>A map file that can't be used, with where the problem is.</summary>
    public sealed class BlockPlanException : Exception
    {
        /// <summary>The 1-based line of the problem, or 0 when it isn't at one spot.</summary>
        public int Line { get; }

        /// <summary>The 1-based column of the problem, or 0 when it isn't at one spot.</summary>
        public int Column { get; }

        public BlockPlanException(string problem, int line, int column)
            : base(Describe(problem, line, column))
        {
            Line = line;
            Column = column;
        }

        private static string Describe(string problem, int line, int column)
        {
            if (line > 0 && column > 0)
                return "Map line " + line + ", column " + column + ": " + problem;
            if (line > 0)
                return "Map line " + line + ": " + problem;
            return "Map: " + problem;
        }
    }
}
