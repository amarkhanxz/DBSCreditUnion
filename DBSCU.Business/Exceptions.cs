using System;
using System.Collections.Generic;
using System.Linq;

namespace DBSCU.Business
{
    /// <summary>
    /// Raised when user input fails validation. Holds every problem found so the
    /// user can correct them all at once.
    /// </summary>
    [Serializable]
    public class ValidationException : Exception
    {
        public IList<string> Errors { get; private set; }

        public ValidationException(IEnumerable<string> errors)
            : base(BuildMessage(errors))
        {
            Errors = errors.ToList();
        }

        public ValidationException(string error)
            : this(new[] { error })
        {
        }

        private static string BuildMessage(IEnumerable<string> errors)
        {
            return "Please correct the following:" + Environment.NewLine + " • "
                   + string.Join(Environment.NewLine + " • ", errors);
        }
    }

    /// <summary>
    /// Raised when a banking rule prevents an operation, for example insufficient funds
    /// or an external transfer from a savings account.
    /// </summary>
    [Serializable]
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message) : base(message) { }
        public BusinessRuleException(string message, Exception inner) : base(message, inner) { }
    }
}
