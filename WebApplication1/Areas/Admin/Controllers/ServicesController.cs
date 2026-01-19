using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using PortfolioWeb.Areas.Admin.Models;
using PortfolioWeb.Data;
using PortfolioWeb.Models;

namespace PortfolioWeb.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,User")]
public class ServicesController : Controller
{
    private readonly PortfolioRepository _repo;
    private readonly ILogger<ServicesController> _logger;

    private const string PortfolioUserIdClaim = "PortfolioUserId";

    public ServicesController(PortfolioRepository repo, ILogger<ServicesController> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? userId = null)
    {
        var contextUserId = ResolveContextUserId(userId);
        if (User.IsInRole("User") && contextUserId is null)
        {
            return Forbid();
        }

        ViewData["UserId"] = contextUserId;
        var rows = await _repo.GetServicesAllAsync(contextUserId);
        return View(rows);
    }

    [HttpGet]
    public IActionResult Create(int? userId = null)
    {
        var contextUserId = ResolveContextUserId(userId);
        if (User.IsInRole("User") && contextUserId is null)
        {
            return Forbid();
        }

        ViewData["UserId"] = contextUserId;
        return View(new ServiceEditModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceEditModel input, int? userId = null)
    {
        var contextUserId = ResolveContextUserId(userId);
        if (User.IsInRole("User") && contextUserId is null)
        {
            return Forbid();
        }

        ViewData["UserId"] = contextUserId;

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        try
        {
            var row = new ServiceRecord
            {
                UserId = contextUserId is null ? null : (uint)contextUserId.Value,
                Title = input.Title?.Trim() ?? string.Empty,
                Description = input.Description ?? string.Empty,
                Pricing = string.IsNullOrWhiteSpace(input.Pricing) ? null : input.Pricing.Trim(),
                Tags = string.IsNullOrWhiteSpace(input.Tags) ? null : input.Tags.Trim(),
                DisplayOrder = input.DisplayOrder,
                IsActive = input.IsActive ? 1 : 0,
            };

            await _repo.InsertServiceAsync(row);
            return RedirectToAction("Index", new { userId = User.IsInRole("Admin") ? contextUserId : null });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create service.");
            ModelState.AddModelError(string.Empty, "Unable to save right now.");
            return View(input);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, int? userId = null)
    {
        var contextUserId = ResolveContextUserId(userId);
        if (User.IsInRole("User") && contextUserId is null)
        {
            return Forbid();
        }

        var row = await _repo.GetServiceByIdAsync(id);
        if (row is null)
        {
            return NotFound();
        }

        if (User.IsInRole("User"))
        {
            var owner = row.UserId.HasValue ? (int)row.UserId.Value : (int?)null;
            if (owner != contextUserId)
            {
                return Forbid();
            }
        }

        ViewData["UserId"] = User.IsInRole("Admin") ? (row.UserId.HasValue ? (int)row.UserId.Value : contextUserId) : contextUserId;

        var model = new ServiceEditModel
        {
            Id = row.Id,
            Title = row.Title,
            Description = row.Description,
            Pricing = row.Pricing,
            Tags = row.Tags,
            DisplayOrder = row.DisplayOrder,
            IsActive = row.IsActive == 1,
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ServiceEditModel input, int? userId = null)
    {
        var contextUserId = ResolveContextUserId(userId);
        if (User.IsInRole("User") && contextUserId is null)
        {
            return Forbid();
        }

        ViewData["UserId"] = contextUserId;

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        try
        {
            var existing = await _repo.GetServiceByIdAsync((int)input.Id);
            if (existing is null)
            {
                return NotFound();
            }

            if (User.IsInRole("User"))
            {
                var owner = existing.UserId.HasValue ? (int)existing.UserId.Value : (int?)null;
                if (owner != contextUserId)
                {
                    return Forbid();
                }
            }

            var row = new ServiceRecord
            {
                Id = input.Id,
                Title = input.Title?.Trim() ?? string.Empty,
                Description = input.Description ?? string.Empty,
                Pricing = string.IsNullOrWhiteSpace(input.Pricing) ? null : input.Pricing.Trim(),
                Tags = string.IsNullOrWhiteSpace(input.Tags) ? null : input.Tags.Trim(),
                DisplayOrder = input.DisplayOrder,
                IsActive = input.IsActive ? 1 : 0,
            };

            await _repo.UpdateServiceAsync(row);
            return RedirectToAction("Index", new { userId = User.IsInRole("Admin") ? (existing.UserId.HasValue ? (int)existing.UserId.Value : contextUserId) : null });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update service.");
            ModelState.AddModelError(string.Empty, "Unable to save right now.");
            return View(input);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? userId = null)
    {
        var contextUserId = ResolveContextUserId(userId);
        if (User.IsInRole("User") && contextUserId is null)
        {
            return Forbid();
        }

        var existing = await _repo.GetServiceByIdAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        if (User.IsInRole("User"))
        {
            var owner = existing.UserId.HasValue ? (int)existing.UserId.Value : (int?)null;
            if (owner != contextUserId)
            {
                return Forbid();
            }
        }

        await _repo.DeleteServiceAsync(id);
        return RedirectToAction("Index", new { userId = User.IsInRole("Admin") ? (existing.UserId.HasValue ? (int)existing.UserId.Value : contextUserId) : null });
    }

    private int? ResolveContextUserId(int? userId)
    {
        if (User.IsInRole("User"))
        {
            var claim = User.FindFirstValue(PortfolioUserIdClaim);
            return int.TryParse(claim, out var parsed) && parsed > 0 ? parsed : null;
        }

        if (User.IsInRole("Admin"))
        {
            return userId is not null && userId.Value > 0 ? userId.Value : null;
        }

        return null;
    }
}
