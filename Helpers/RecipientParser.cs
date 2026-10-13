using MimeKit;

namespace SmtpMailShooter.Helpers
{
    public static class RecipientParser
    {
        public const int MaxRecipients = 50;

        /// <summary>Accepts commas and/or semicolons. Removes duplicates. Throws FormatException on a bad address.</summary>
        public static List<MailboxAddress> Parse(string? value)
        {
            var entries = (value ?? string.Empty).Split(new[] { ',', ';' },
                StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            if (entries.Length == 0 || entries.Length > MaxRecipients)
                throw new FormatException("Invalid recipient count.");

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<MailboxAddress>();
            foreach (var entry in entries)
            {
                var mailbox = MailboxAddress.Parse(entry);
                if (seen.Add(mailbox.Address)) result.Add(mailbox);
            }
            return result;
        }
    }
}
