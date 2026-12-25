using SMS.BLL.Contracts;
using BLL.Managers.Base;
using SMS.DAL.Contracts;
using SMS.Entities;
using SMS.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Managers
{
    /// <summary>Outcome of saving a signature: the saved row, or an English error for the localizer.</summary>
    public sealed record ReportSignatureResult(ReportSignature Signature, string Error)
    {
        public bool Succeeded => Error == null;
        public static ReportSignatureResult Fail(string error) => new(null, error);
    }

    public class ReportSignatureManager : Manager<ReportSignature>, IReportSignatureManager
    {
        public const int MaxText = 100;

        private readonly IReportSignatureRepository _repository;

        public ReportSignatureManager(IReportSignatureRepository repository) : base(repository)
        {
            _repository = repository;
        }

        public Task<List<ReportSignature>> GetListAsync() => _repository.GetListAsync();

        public Task<ReportSignature> GetActiveAsync(SignatureDocument document) => _repository.GetActiveAsync(document);

        /// <summary>Checks and tidies the input without saving. Returns an English error, or null.</summary>
        public static string Validate(ReportSignature input)
        {
            if (input == null) return "Nothing to save.";
            if (!Enum.IsDefined(typeof(SignatureDocument), input.Document)) return "Choose the document this signature is for.";
            input.Title = input.Title?.Trim();
            input.SignerName = string.IsNullOrWhiteSpace(input.SignerName) ? null : input.SignerName.Trim();
            if (string.IsNullOrEmpty(input.Title)) return "Enter the title printed under the signature.";
            if (input.Title.Length > MaxText || input.SignerName?.Length > MaxText) return "Keep the title and name to 100 characters or fewer.";
            if (string.IsNullOrEmpty(input.ImageFile)) return "Upload the signature image.";
            return null;
        }

        public async Task<ReportSignatureResult> SaveAsync(ReportSignature input, string user)
        {
            var error = Validate(input);
            if (error != null) return ReportSignatureResult.Fail(error);

            var now = DateTime.Now;
            if (input.Id == 0)
            {
                input.CreatedBy = user;
                input.CreatedAt = now;
            }
            else if (await _repository.GetByIdAsync(input.Id) == null)
            {
                return ReportSignatureResult.Fail("This signature no longer exists.");
            }
            input.EditedBy = user;
            input.EditedAt = now;

            var saved = await _repository.SaveAsync(input);
            return saved == null ? ReportSignatureResult.Fail("This signature no longer exists.") : new ReportSignatureResult(saved, null);
        }
    }
}
