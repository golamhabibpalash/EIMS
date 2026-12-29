using SMS.Entities.Donations;
using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace SMS.BLL.Managers.Accounting
{
    /// <summary>The pure Finance › Donations rules: numbering, donor checks, narration.</summary>
    public static class DonationRules
    {
        public const string DonorCodePrefix = "D-";

        /// <summary>D-00001, D-00002 … (never reused: the last code, not the count, decides).</summary>
        public static string NextDonorCode(string lastCode) => AccountingRules.NextNumber(DonorCodePrefix, lastCode);

        /// <summary>Money receipts are numbered per year: DON-2026-00001.</summary>
        public static string ReceiptPrefix(DateTime date) => $"DON-{date.Year.ToString(CultureInfo.InvariantCulture)}-";

        public static string NextReceiptNo(DateTime date, string lastNo) => AccountingRules.NextNumber(ReceiptPrefix(date), lastNo);

        private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        /// <summary>Trims the donor's text fields in place; empty optional fields become null.</summary>
        public static void Normalise(Donor donor)
        {
            if (donor == null) return;
            donor.Name = donor.Name?.Trim();
            donor.NameBangla = Clean(donor.NameBangla, 150);
            donor.ContactPerson = Clean(donor.ContactPerson, 150);
            donor.Phone = NormalisePhone(donor.Phone);
            donor.Email = Clean(donor.Email, 150);
            donor.Address = Clean(donor.Address, 300);
            donor.Note = Clean(donor.Note, 500);
            donor.PriorDonations = Math.Round(donor.PriorDonations, 2, MidpointRounding.AwayFromZero);
            if (donor.DonorSince.HasValue) donor.DonorSince = donor.DonorSince.Value.Date;
        }

        /// <summary>Keeps digits and a leading +; null when nothing is left.</summary>
        public static string NormalisePhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return null;
            var trimmed = phone.Trim();
            var digits = new string(trimmed.Where(char.IsDigit).ToArray());
            if (digits.Length == 0) return null;
            return (trimmed.StartsWith("+") ? "+" : "") + digits;
        }

        /// <summary>Null when the donor can be saved, otherwise the (English) reason.</summary>
        public static string ValidateDonor(Donor donor, DateTime today)
        {
            if (donor == null) return "The donor is empty.";
            if (string.IsNullOrEmpty(donor.Name)) return "Enter the donor's name.";
            if (donor.Name.Length > 150) return "The donor's name can be at most 150 characters.";
            if (!Enum.IsDefined(typeof(DonorType), donor.DonorType)) return "Choose the donor type.";
            if (donor.Phone != null && (donor.Phone.Length < 6 || donor.Phone.Length > 20)) return "Enter a valid phone number.";
            if (donor.Email != null && !EmailPattern.IsMatch(donor.Email)) return "Enter a valid email address.";
            if (donor.PriorDonations < 0) return "The amount given before cannot be negative.";
            if (donor.PriorDonations > AccountingRules.MaxAmount) return "The amount is too large.";
            if (donor.DonorSince.HasValue && donor.DonorSince.Value.Date > today.Date) return "The donor-since date cannot be in the future.";
            return null;
        }

        /// <summary>What the receipt voucher says: "Donation (Zakat) from Rahim Uddin: note".</summary>
        public static string Narration(string fundName, string donorName, string note)
        {
            var text = $"Donation ({fundName}) from {donorName}";
            if (!string.IsNullOrWhiteSpace(note)) text += $": {note.Trim()}";
            return AccountingRules.Trim(text, 500);
        }

        private static string Clean(string value, int max) =>
            string.IsNullOrWhiteSpace(value) ? null : AccountingRules.Trim(value.Trim(), max);
    }
}
