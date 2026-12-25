using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.BLL.Managers;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.Enums;
using SMS_App.MultiTenancy;
using SMS_App.Utilities.Reports;
using Xunit;

namespace SMS.Tests.ReportSignatures
{
    /// <summary>Admin › Institute › Signatures: one printed signature per document, and the older signature.jpg until one is set.</summary>
    public class ReportSignatureTests : IDisposable
    {
        private readonly ApplicationDbContext _db;
        private readonly ReportSignatureManager _manager;
        private readonly string _root = Path.Combine(Path.GetTempPath(), "sig-tests-" + Guid.NewGuid().ToString("N"));

        public ReportSignatureTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .Options);
            _manager = new ReportSignatureManager(new ReportSignatureRepository(_db));
        }

        public void Dispose()
        {
            _db.Dispose();
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private static ReportSignature New(SignatureDocument doc, string title, bool active = true) =>
            new() { Document = doc, Title = title, ImageFile = Guid.NewGuid().ToString("N") + ".png", IsActive = active };

        [Fact]
        public async Task Activating_a_signature_switches_off_the_others_of_the_same_document_only()
        {
            var first = (await _manager.SaveAsync(New(SignatureDocument.AdmitCard, "Head Teacher"), "u1")).Signature;
            var markSheet = (await _manager.SaveAsync(New(SignatureDocument.MarkSheet, "Controller of Examination"), "u1")).Signature;
            var second = (await _manager.SaveAsync(New(SignatureDocument.AdmitCard, "Controller of Examinations"), "u1")).Signature;

            var all = await _manager.GetListAsync();
            Assert.False(all.Single(s => s.Id == first.Id).IsActive);
            Assert.True(all.Single(s => s.Id == second.Id).IsActive);
            Assert.True(all.Single(s => s.Id == markSheet.Id).IsActive);
            Assert.Equal(second.Id, (await _manager.GetActiveAsync(SignatureDocument.AdmitCard)).Id);
        }

        [Fact]
        public async Task Editing_keeps_the_image_and_tidies_the_text()
        {
            var saved = (await _manager.SaveAsync(New(SignatureDocument.AdmitCard, "Head Teacher"), "u1")).Signature;
            var result = await _manager.SaveAsync(new ReportSignature
            {
                Id = saved.Id, Document = SignatureDocument.AdmitCard, Title = "  Principal  ", SignerName = "   ",
                ImageFile = saved.ImageFile, IsActive = false
            }, "u2");

            Assert.True(result.Succeeded);
            var row = await _manager.GetByIdAsync(saved.Id);
            Assert.Equal("Principal", row.Title);
            Assert.Null(row.SignerName);
            Assert.Equal(saved.ImageFile, row.ImageFile);
            Assert.False(row.IsActive);
            Assert.Equal("u2", row.EditedBy);
            Assert.Null(await _manager.GetActiveAsync(SignatureDocument.AdmitCard));
        }

        [Theory]
        [InlineData(1, "", "x.png", "Enter the title printed under the signature.")]
        [InlineData(1, "Principal", null, "Upload the signature image.")]
        [InlineData(9, "Principal", "x.png", "Choose the document this signature is for.")]
        public void Invalid_input_is_refused(int document, string title, string image, string error) =>
            Assert.Equal(error, ReportSignatureManager.Validate(new ReportSignature { Document = (SignatureDocument)document, Title = title, ImageFile = image }));

        [Fact]
        public void Too_long_title_is_refused() =>
            Assert.NotNull(ReportSignatureManager.Validate(New(SignatureDocument.MarkSheet, new string('a', 101))));

        [Fact]
        public async Task Editing_a_deleted_signature_fails()
        {
            var result = await _manager.SaveAsync(new ReportSignature { Id = 999, Document = SignatureDocument.AdmitCard, Title = "X", ImageFile = "a.png" }, "u1");
            Assert.False(result.Succeeded);
        }

        [Fact]
        public async Task Documents_print_the_active_signature_otherwise_the_older_signature_jpg()
        {
            var storage = new FolderStorage(_root);
            var store = new SignatureFileStore(storage, _manager);
            Directory.CreateDirectory(Path.Combine(_root, "www", "Images", "Institute"));
            await File.WriteAllBytesAsync(Path.Combine(_root, "www", "Images", "Institute", "signature.jpg"), new byte[] { 1, 2, 3 });

            var before = await store.ForDocumentAsync(SignatureDocument.AdmitCard);
            Assert.Equal(Convert.ToBase64String(new byte[] { 1, 2, 3 }), before.ImageBase64);
            Assert.Equal("Controller of Examinations", before.Title);

            var file = Guid.NewGuid().ToString("N") + ".png";
            Directory.CreateDirectory(storage.PrivatePath("Signatures"));
            await File.WriteAllBytesAsync(Path.Combine(storage.PrivatePath("Signatures"), file), new byte[] { 9, 9 });
            await _manager.SaveAsync(new ReportSignature { Document = SignatureDocument.AdmitCard, Title = "Principal", SignerName = "A. Rahman", ImageFile = file, IsActive = true }, "u1");

            var after = await store.ForDocumentAsync(SignatureDocument.AdmitCard);
            Assert.Equal(Convert.ToBase64String(new byte[] { 9, 9 }), after.ImageBase64);
            Assert.Equal("Principal", after.Title);
            Assert.Equal("A. Rahman", after.SignerName);
            Assert.Equal("Controller of Examination", (await store.ForDocumentAsync(SignatureDocument.MarkSheet, "Controller of Examination")).Title);
        }

        [Theory]
        [InlineData("0123456789abcdef0123456789abcdef.png", true)]
        [InlineData("../../appsettings.json", false)]
        [InlineData("0123456789abcdef0123456789abcdef.pdf", false)]
        public void Only_issued_file_names_are_opened(string name, bool ok) => Assert.Equal(ok, SignatureFileStore.IsStoredName(name));

        private sealed class FolderStorage : ITenantFileStorage
        {
            private readonly string _root;
            public FolderStorage(string root) { _root = root; }
            public string WebRootPath => Path.Combine(_root, "www");
            public string PrivatePath(string folder) => Path.Combine(_root, "private", folder);
        }
    }
}
