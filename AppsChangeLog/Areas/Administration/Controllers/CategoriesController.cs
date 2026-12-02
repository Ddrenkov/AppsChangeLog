using AppsChangeLog.Security;
using AppsChangeLog.Services;
using AppsChangeLog.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppsChangeLog.Areas.Administration.Controllers;

[Area("Administration")]
    [Authorize(Roles = RoleNames.Administrator)]
public class CategoriesController : Controller
{
    private readonly ICategoryService categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        this.categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = await categoryService.GetAllAsync(User);
        if (categories == null) return Forbid();
        return View(categories);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var category = await categoryService.GetByIdAsync(id, User);
        if (category == null) return NotFound();
        return View(category);
    }

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await categoryService.CreateAsync(model.Name, User);
            if (result.Status == CategoryOperationStatus.Forbidden) return Forbid();
            if (result.Status == CategoryOperationStatus.Success)
                return RedirectToAction(nameof(Index));
            AddErrors(result);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await categoryService.GetByIdAsync(id, User);
        if (category == null) return NotFound();
        return View(new CategoryFormViewModel { Id = category.Id, Name = category.Name });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        if (await categoryService.GetByIdAsync(id, User) == null) return NotFound();
        if (ModelState.IsValid)
        {
            var result = await categoryService.UpdateAsync(id, model.Name, User);
            if (result.Status == CategoryOperationStatus.NotFound) return NotFound();
            if (result.Status == CategoryOperationStatus.Forbidden) return Forbid();
            if (result.Status == CategoryOperationStatus.Success)
                return RedirectToAction(nameof(Index));
            AddErrors(result);
        }

        model.Id = id;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await categoryService.GetByIdAsync(id, User);
        if (category == null) return NotFound();
        return View(category);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await categoryService.DeleteAsync(id, User);
        if (result.Status == CategoryOperationStatus.NotFound) return NotFound();
        if (result.Status == CategoryOperationStatus.Forbidden) return Forbid();
        if (result.Status == CategoryOperationStatus.Success)
            return RedirectToAction(nameof(Index));

        var category = await categoryService.GetByIdAsync(id, User);
        if (category == null) return NotFound();
        AddErrors(result);
        return View("Delete", category);
    }

    private void AddErrors(CategoryOperationResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.Key, error.Value);
    }
}
