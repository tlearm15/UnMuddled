using GroupProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GroupProject.Controllers;

[Authorize(Roles = "Admin, Staff, Member")]
public class ItemController : Controller
{
    private readonly UnMuddledDbContext _context;

    public ItemController(UnMuddledDbContext context)
    {
        _context = context;
    }

    //JL - GETS THE ITEMS AND FILTERS THEM BASED ON THE SEARCH TERM, CATEGORY, ROOM TAG, AND RECYCLABLE STATUS 

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? searchTerm, int? categoryId, RoomTag? roomTag, bool? isRecyclable)
    {
        var items = _context.Items
            .AsNoTracking()
            .Include(i => i.Category)
            .Include(i => i.Images)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.ToLower().Trim();
            items = items.Where(i => i.ItemName.ToLower().Contains(term) || i.Description.ToLower().Contains(term));
        }

        if (categoryId.HasValue)
        {
            items = items.Where(i => i.CategoryID == categoryId.Value);
        }

        if (roomTag.HasValue)
        {
            items = items.Where(i => i.RoomTag == roomTag.Value);
        }

        if (isRecyclable.HasValue)
        {
            items = items.Where(i => i.IsRecyclable == isRecyclable.Value);
        }

        var itemList = await items
            .OrderBy(i =>
                i.ItemName.ToLower()) // TL - Sorts items as lower case so casing does not matter for alphabetical sorting
            .ToListAsync();

        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync(),
            nameof(Category.CategoryID),
            nameof(Category.CategoryName),
            categoryId);

        ViewBag.SearchTerm = searchTerm;
        ViewBag.SelectedCategoryId = categoryId;
        ViewBag.SelectedRoomTag = roomTag;
        ViewBag.SelectedIsRecyclable = isRecyclable;

        return View(itemList);
    }

    // JL - GETS THE DETAILS OF A SPECIFIC ITEM BASED ON ITS ID 

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var item = await _context.Items
            .Include(i => i.Category)
            .Include(i => i.Images)
            .FirstOrDefaultAsync(i => i.ItemID == id);

        if (item is null)
        {
            return NotFound();
        }

        return View(item);
    }

    //JL -  CREATES A NEW ITEM AND POPULATES THE CATEGORY DROPDOWN LIST 
    public IActionResult Create()
    {
        ViewBag.Categories = new SelectList(
            _context.Categories.OrderBy(c => c.CategoryName).ToList(),
            nameof(Category.CategoryID),
            nameof(Category.CategoryName));

        //JM - Populates the RoomTag dropdown list with the values from the RoomTag enum
        ViewBag.RoomTags = new SelectList(Enum.GetValues<RoomTag>());

        //JM - Populates DisposalLocations dropdown list with the values from the DisposalLocation table
        // The DisplayText is formatted to show the LocationName followed by the address details for the dropdown.
        // Multiple locations can be selected
        ViewBag.DisposalLocations = new MultiSelectList(
            _context.DisposalLocations
                .OrderBy(d => d.LocationName)
                .Select(d => new
                {
                    d.DisposalID,
                    DisplayText = $"{d.LocationName}, {d.Postcode}"
                })
                .ToList(),
            "DisposalID",
            "DisplayText"
        );
        return View();
    }

    //JL -  CREATES A NEW ITEM AND SAVES IT TO THE DATABASE IF THE MODEL STATE IS VALID, OTHERWISE RETURNS THE VIEW WITH THE CATEGORY DROPDOWN LIST POPULATED
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Item item, int[]? selectedDisposalIds)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = new SelectList(
                await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync(),
                nameof(Category.CategoryID),
                nameof(Category.CategoryName),
                item.CategoryID);

            //JM - Populates the RoomTag dropdown list with the values from the RoomTag enum and selects the current value of item.RoomTag
            ViewBag.RoomTags = new SelectList(Enum.GetValues<RoomTag>(), item.RoomTag);

            //JM - Populates the DisposalLocations dropdown list with the values from the DisposalLocation table and selects the current value of item.DisposalID
            // The DisplayText is formatted to show the LocationName followed by the address details for the dropdown.
            // Multiple locations can be selected
            // selectedDisposalIds used to keep the selected disposal locations when the form is re-rendered due to validation errors
            ViewBag.DisposalLocations = new MultiSelectList(
                await _context.DisposalLocations
                    .OrderBy(d => d.LocationName)
                    .Select(d => new
                    {
                        d.DisposalID,
                        DisplayText = $"{d.LocationName}, {d.Postcode}"
                    })
                    .ToListAsync(),
                "DisposalID",
                "DisplayText",
                selectedDisposalIds);
            return View(item);
        }

        //JM - Link the selected disposal locations to the item by creating ItemDisposal objects and adding them to the ItemDisposals collection of the item
        //length > 0 check ensures that the array is not empty before iterating through it
        if (selectedDisposalIds != null && selectedDisposalIds.Length > 0)
            //if (selectedDisposalIds is { Length: > 0 })
        {
            foreach (var disposalId in selectedDisposalIds)
            {
                item.ItemDisposals.Add(new ItemDisposal
                {
                    DisposalID = disposalId
                });
            }
        }

        _context.Add(item);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    //JL - CREATES AN EDIT VIEW FOR A SPECIFIC ITEM BASED ON ITS ID AND POPULATES THE CATEGORY DROPDOWN LIST 
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _context.Items.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync(),
            nameof(Category.CategoryID),
            nameof(Category.CategoryName),
            item.CategoryID);

        return View(item);
    }

    // JL - UPDATES A SPECIFIC ITEM BASED ON ITS ID AND THE PROVIDED ITEM OBJECT, SAVES CHANGES TO THE DATABASE IF THE MODEL STATE IS VALID, OTHERWISE RETURNS THE VIEW WITH THE CATEGORY DROPDOWN LIST POPULATED 
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Item item)
    {
        if (id != item.ItemID)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = new SelectList(
                await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync(),
                nameof(Category.CategoryID),
                nameof(Category.CategoryName),
                item.CategoryID);

            return View(item);
        }

        try
        {
            _context.Update(item);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Items.AnyAsync(e => e.ItemID == id))
            {
                return NotFound();
            }

            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    // JL - DELETES A SPECIFIC ITEM BASED ON ITS ID AND CONFIRMS THE DELETION, REMOVING IT FROM THE DATABASE 
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.Items
            .Include(i => i.Category)
            .FirstOrDefaultAsync(i => i.ItemID == id);

        if (item is null)
        {
            return NotFound();
        }

        return View(item);
    }

    // JL - CONFIRMS THE DELETION OF A SPECIFIC ITEM BASED ON ITS ID AND REMOVES IT FROM THE DATABASE -JL
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _context.Items.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        _context.Items.Remove(item);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}