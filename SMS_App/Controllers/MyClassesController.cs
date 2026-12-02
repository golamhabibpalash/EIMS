using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SMS_App.Utilities.ClassTeachers;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>A teacher's own current class / section assignments, with a way into their attendance.</summary>
[Authorize]
public class MyClassesController : Controller
{
    private readonly IClassTeacherAccess _access;

    public MyClassesController(IClassTeacherAccess access)
    {
        _access = access;
    }

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _access.GetMyAssignmentsAsync(User));
}
