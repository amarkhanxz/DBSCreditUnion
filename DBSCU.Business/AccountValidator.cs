using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DBSCU.Models;

namespace DBSCU.Business
{
    /// <summary>
    /// Validation rules for the data captured on the New / Edit Account screens (REQ 6, REQ 7)
    /// and for monetary amounts (REQ 8, REQ 9).
    /// </summary>
    public static class AccountValidator
    {
        public const int MinAccountNumber = 10000000;
        public const int MaxAccountNumber = 99999999;
        public const int MinSortCode = 100000;
        public const int MaxSortCode = 999999;

        private static readonly Regex NameRegex = new Regex(@"^[\p{L}][\p{L} '\-\.]*$", RegexOptions.Compiled);
        private static readonly Regex EmailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$", RegexOptions.Compiled);
        private static readonly Regex PhoneRegex = new Regex(@"^\+?[0-9 ()\-]{7,20}$", RegexOptions.Compiled);

        /// <summary>
        /// Validates an account. When <paramref name="isNew"/> is false the read-only fields
        /// (name, initial balance, number, sort code) are not re-checked.
        /// Returns an empty list when the account is valid.
        /// </summary>
        public static IList<string> Validate(Account account, bool isNew)
        {
            var errors = new List<string>();
            if (account == null)
            {
                errors.Add("No account details were supplied.");
                return errors;
            }

            if (isNew)
            {
                CheckName(account.FirstName, "First name", errors);
                CheckName(account.Surname, "Surname", errors);

                if (!IsValidAccountNumber(account.AccountNumber))
                    errors.Add("Account number must be 8 digits.");
                if (!IsValidSortCode(account.SortCode))
                    errors.Add("Sort code must be 6 digits.");
                if (account.InitialBalance < 0)
                    errors.Add("Initial balance cannot be negative.");
                else if (!HasAtMostTwoDecimalPlaces(account.InitialBalance))
                    errors.Add("Initial balance can have at most 2 decimal places.");
            }

            if (string.IsNullOrWhiteSpace(account.Email))
                errors.Add("Email is required.");
            else if (account.Email.Trim().Length > 100 || !EmailRegex.IsMatch(account.Email.Trim()))
                errors.Add("Email is not a valid email address.");

            if (string.IsNullOrWhiteSpace(account.Phone))
                errors.Add("Phone is required.");
            else if (!PhoneRegex.IsMatch(account.Phone.Trim()) || account.Phone.Count(char.IsDigit) < 7)
                errors.Add("Phone must contain at least 7 digits and only digits, spaces, +, - or brackets.");

            CheckText(account.AddressLine1, "Address line 1", 100, true, errors);
            CheckText(account.AddressLine2, "Address line 2", 100, false, errors);
            CheckText(account.City, "City", 50, true, errors);

            if (!Counties.IsValid(account.County))
                errors.Add("Please select a county from the list.");

            if (account.OverdraftLimit < 0)
                errors.Add("Overdraft limit cannot be negative.");
            else if (!HasAtMostTwoDecimalPlaces(account.OverdraftLimit))
                errors.Add("Overdraft limit can have at most 2 decimal places.");

            return errors;
        }

        /// <summary>Checks a lodgement / withdrawal / transfer amount: greater than zero, max 2 decimals.</summary>
        public static void ValidateAmount(decimal amount)
        {
            if (amount <= 0)
                throw new ValidationException("The amount must be greater than 0.");
            if (!HasAtMostTwoDecimalPlaces(amount))
                throw new ValidationException("The amount can have at most 2 decimal places.");
        }

        public static bool IsValidAccountNumber(int number)
        {
            return number >= MinAccountNumber && number <= MaxAccountNumber;
        }

        public static bool IsValidSortCode(int sortCode)
        {
            return sortCode >= MinSortCode && sortCode <= MaxSortCode;
        }

        public static bool HasAtMostTwoDecimalPlaces(decimal value)
        {
            return decimal.Round(value, 2) == value;
        }

        private static void CheckName(string value, string label, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(value))
                errors.Add(label + " is required.");
            else if (value.Trim().Length > 50)
                errors.Add(label + " cannot be longer than 50 characters.");
            else if (!NameRegex.IsMatch(value.Trim()))
                errors.Add(label + " can only contain letters, spaces, apostrophes and hyphens.");
        }

        private static void CheckText(string value, string label, int maxLength, bool required, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                if (required) errors.Add(label + " is required.");
            }
            else if (value.Trim().Length > maxLength)
            {
                errors.Add(string.Format("{0} cannot be longer than {1} characters.", label, maxLength));
            }
        }
    }
}
