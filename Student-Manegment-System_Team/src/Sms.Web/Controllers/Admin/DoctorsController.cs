using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sms.Web.Common;
using Sms.Web.Services.Admin;
using Sms.Web.ViewModels.Admin.Doctors;

namespace Sms.Web.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/Doctors")]
public sealed class DoctorsController(IDoctorService doctorService) : Controller
{
    private const string ViewsPath = "~/Views/Admin/Doctors/";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        ViewData["Search"] = search;
        var result = await doctorService.GetAllAsync(search, page, pageSize);
        if (!result.IsSuccess)
        {
            return BadRequest(result.Error);
        }

        return View($"{ViewsPath}Index.cshtml", result.Value);
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View($"{ViewsPath}Create.cshtml", new DoctorCreateVm());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DoctorCreateVm model)
    {
        if (!ModelState.IsValid)
        {
            return View($"{ViewsPath}Create.cshtml", model);
        }

        var result = await doctorService.CreateAsync(model);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? ValidationMessages.InvalidRequest);
            return View($"{ViewsPath}Create.cshtml", model);
        }

        return RedirectToAction(nameof(Details), new { id = result.Value!.DoctorId });
    }

    [HttpGet("{id:int}/Details")]
    public async Task<IActionResult> Details(int id)
    {
        var result = await doctorService.GetByIdAsync(id);
        return result.IsSuccess
            ? View($"{ViewsPath}Details.cshtml", result.Value)
            : NotFound();
    }

    [HttpGet("{id:int}/Edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await doctorService.GetByIdAsync(id);
        if (!result.IsSuccess)
        {
            return NotFound();
        }

        var doctor = result.Value!;
        return View($"{ViewsPath}Edit.cshtml", new DoctorEditVm
        {
            DoctorId = doctor.DoctorId,
            FullName = doctor.FullName,
            Email = doctor.Email,
            Department = doctor.Department
        });
    }

    [HttpPost("{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DoctorEditVm model)
    {
        if (!ModelState.IsValid)
        {
            return View($"{ViewsPath}Edit.cshtml", model);
        }

        var result = await doctorService.UpdateAsync(id, model);
        if (result.IsSuccess)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        if (result.Error == ValidationMessages.NotFound)
        {
            return NotFound();
        }

        ModelState.AddModelError(string.Empty, result.Error ?? ValidationMessages.InvalidRequest);
        return View($"{ViewsPath}Edit.cshtml", model);
    }

    [HttpPost("{id:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await doctorService.SoftDeleteAsync(id);
        if (!result.IsSuccess)
        {
            return result.Error == ValidationMessages.NotFound ? NotFound() : BadRequest(result.Error);
        }

        return RedirectToAction(nameof(Index));
    }
}
