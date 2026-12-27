using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public sealed class InvalidDefinitionException : Exception
    {
        public InvalidDefinitionException(IReadOnlyList<DefinitionProblem> problems)
            : base(string.Join(", ", problems.Select(problem => problem.Kind + " " + problem.ElementId)))
        {
            Problems = problems;
        }

        public IReadOnlyList<DefinitionProblem> Problems { get; }
    }
}
