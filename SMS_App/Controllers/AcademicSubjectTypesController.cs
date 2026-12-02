using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.DB;
using SMS.Entities;

namespace SMS_App.Controllers
{
    [Authorize(Roles = "SuperAdmin, Admin")]
    public class AcademicSubjectTypesController : Controller
    {
        private readonly IAcademicSubjectTypeManager _academicSubjectTypeManager;
        private readonly ILogger<AcademicSubjectTypesController> logger;
        private readonly IStringLocalizer<SharedResource> _l;

        public AcademicSubjectTypesController(IAcademicSubjectTypeManager academicSubjectTypeManager, ILogger<AcademicSubjectTypesController> _logger,
            IStringLocalizer<SharedResource> localizer)
        {
            _academicSubjectTypeManager = academicSubjectTypeManager;
            logger = _logger;
            _l = localizer;
        }

        // GET: AcademicSubjectTypes
        [Authorize(Policy = "IndexAcademicSubjectTypesPolicy")]
        public async Task<IActionResult> Index()
        {
            
            return View(await _academicSubjectTypeManager.GetAllAsync());
        }

        // GET: AcademicSubjectTypes/Details/5
        [Authorize(Policy = "DetailsAcademicSubjectTypesPolicy")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var academicSubjectType = await _academicSubjectTypeManager.GetByIdAsync((int)id);
            if (academicSubjectType == null)
            {
                return NotFound();
            }

            return View(academicSubjectType);
        }

        // GET: AcademicSubjectTypes/Create
        [Authorize(Policy = "CreateAcademicSubjectTypesPolicy")]
        public IActionResult Create()
        {
            return View(new AcademicSubjectType { Status = true });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CreateAcademicSubjectTypesPolicy")]
        public async Task<IActionResult> Create([Bind("SubjectTypeName,Status")] AcademicSubjectType academicSubjectType)
        {
            await ValidateNameAsync(academicSubjectType, excludeId: 0);
            if (ModelState.IsValid)
            {
                academicSubjectType.CreatedAt = DateTime.Now;
                academicSubjectType.CreatedBy = HttpContext.Session.GetString("UserId");
                academicSubjectType.EditedAt = academicSubjectType.CreatedAt;
                academicSubjectType.EditedBy = academicSubjectType.CreatedBy;

                if (await _academicSubjectTypeManager.AddAsync(academicSubjectType))
                {
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, _l["The subject type could not be saved. Please try again."]);
            }
            return View(academicSubjectType);
        }

        // GET: AcademicSubjectTypes/Edit/5
        [Authorize(Policy = "EditAcademicSubjectTypesPolicy")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            

            var academicSubjectType = await _academicSubjectTypeManager.GetByIdAsync((int)id);
            if (academicSubjectType == null)
            {
                return NotFound();
            }
            return View(academicSubjectType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "EditAcademicSubjectTypesPolicy")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,SubjectTypeName,Status")] AcademicSubjectType academicSubjectType)
        {
            if (id != academicSubjectType.Id)
            {
                return NotFound();
            }

            var existing = await _academicSubjectTypeManager.GetByIdAsync(id);
            if (existing == null)
            {
                return NotFound();
            }

            await ValidateNameAsync(academicSubjectType, excludeId: id);
            if (!ModelState.IsValid)
            {
                return View(academicSubjectType);
            }

            // Change only what the form edits; the update writes the whole row, so the
            // Created* columns must come from the stored record, not the (empty) form.
            existing.SubjectTypeName = academicSubjectType.SubjectTypeName;
            existing.Status = academicSubjectType.Status;
            existing.EditedAt = DateTime.Now;
            existing.EditedBy = HttpContext.Session.GetString("UserId");

            if (!await _academicSubjectTypeManager.UpdateAsync(existing))
            {
                ModelState.AddModelError(string.Empty, _l["The subject type could not be saved. Please try again."]);
                return View(academicSubjectType);
            }
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Name is required, at most 100 characters, and unique (ignoring case and spaces).</summary>
        private async Task ValidateNameAsync(AcademicSubjectType model, int excludeId)
        {
            model.SubjectTypeName = model.SubjectTypeName?.Trim();
            var key = nameof(AcademicSubjectType.SubjectTypeName);
            if (string.IsNullOrEmpty(model.SubjectTypeName))
            {
                ModelState.AddModelError(key, _l["Please enter the subject type name."]);
                return;
            }
            if (model.SubjectTypeName.Length > 100)
            {
                ModelState.AddModelError(key, _l["Keep the name under 100 characters."]);
                return;
            }
            var all = await _academicSubjectTypeManager.GetAllAsync();
            if (all.Any(t => t.Id != excludeId && string.Equals(t.SubjectTypeName?.Trim(), model.SubjectTypeName, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(key, _l["A subject type with this name already exists."]);
            }
        }

        // GET: AcademicSubjectTypes/Delete/5
        [Authorize(Policy = "DeleteAcademicSubjectTypesPolicy")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var academicSubjectType = await _academicSubjectTypeManager.GetByIdAsync((int)id);
            if (academicSubjectType == null)
            {
                return NotFound();
            }

            return View(academicSubjectType);
        }

        // POST: AcademicSubjectTypes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "DeleteAcademicSubjectTypesPolicy")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var academicSubjectType = await _academicSubjectTypeManager.GetByIdAsync(id);
            
            await _academicSubjectTypeManager.RemoveAsync(academicSubjectType);
            return RedirectToAction(nameof(Index));
        }

        private bool AcademicSubjectTypeExists(int id)
        {
            var result = _academicSubjectTypeManager.GetByIdAsync(id);
            if (result != null)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
