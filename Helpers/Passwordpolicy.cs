namespace SmtpMailShooter.Helpers
{
    /// <summary>
    /// Central password rules. Call Validate() before hashing a new password.
    /// </summary>
    public static class PasswordPolicy
    {
        public const int MinLength = 12;
        // Upper limit only exists to stop huge inputs from slowing the hasher; it is not a "strength" rule.
        public const int MaxLength = 128;

        private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
        {
            "password", "password1", "password123", "password@123", "admin", "admin123", "admin@123",
            "admin@12345", "adminadmin12", "qwerty123456", "123456789012", "letmein12345", "welcome12345",
            "iloveyou1234", "orionlegals", "orionlegals1"
        };

        public static IReadOnlyList<string> Validate(string? password, string? username = null)
        {
            var errors = new List<string>();
            if (string.IsNullOrEmpty(password))
            {
                errors.Add("Password is required.");
                return errors;
            }

            if (password.Length < MinLength) errors.Add($"Use at least {MinLength} characters.");
            if (password.Length > MaxLength) errors.Add($"Use at most {MaxLength} characters.");
            if (!password.Any(char.IsLetter)) errors.Add("Include at least one letter.");
            if (!password.Any(char.IsUpper)) errors.Add("Include at least one uppercase letter.");
            if (!password.Any(char.IsLower)) errors.Add("Include at least one lowercase letter.");
            if (!password.Any(char.IsDigit)) errors.Add("Include at least one number.");
            if (!password.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)))
                errors.Add("Include at least one symbol (for example ! @ # $ %).");
            if (password != password.Trim()) errors.Add("Remove spaces at the start or end.");
            if (password.Any(char.IsControl)) errors.Add("Remove control characters.");
            if (password.Distinct().Count() < 5) errors.Add("Use a wider variety of characters.");
            if (Common.Contains(password)) errors.Add("This password is too common.");
            if (!string.IsNullOrWhiteSpace(username) && username.Length >= 3 &&
                password.Contains(username, StringComparison.OrdinalIgnoreCase))
                errors.Add("Password must not contain your username.");

            return errors;
        }
    }
}