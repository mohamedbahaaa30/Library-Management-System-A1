using Library_Management_System.Models.VM.Book;
using Library_Management_System.Models.VM.Category;
using Microsoft.AspNetCore.Authorization;
namespace Library_Management_System.Controllers
{
    public class CategoryController : Controller
    {
        private readonly Context _context;
        public CategoryController(Context context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categories = await CategoriesAsDisplay().ToListAsync();
            return categories.Any() ? View(categories) : View("Empty");
        }

        [HttpGet]
        public async Task<IActionResult> GetById(int id)
        {
            var category = await _context.Categories.AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new DisplayCategoryVM
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    BookCount = c.Books!.Count(b => b.IsDeleted != true), 
                    Books = c.Books!
                        .Where(b => b.IsDeleted != true)
                        .Select(b => new DisplayBookVM
                        {
                            Id = b.Id,
                            Title = b.Title,
                            Description = b.Description,
                            PublishYear = b.PublishYear,
                            AvailableCopies = b.AvailableCopies,
                            ISBN = b.ISBN,
                            CategoryName = c.Name,
                            AuthorNames = b.Authors!.Select(a => a.Name).ToList()
                        }).ToList()
                })
                .FirstOrDefaultAsync();

            return category == null ? NotFound() : View(category);
        }
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Create() => View();

        [Authorize(Roles = "Admin")]
        [HttpPost , ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(CreateCategoryVM model)
        {
            if (!ModelState.IsValid)  return View(nameof(Create),model);

            var name = model.Name.Trim();
            if (await _context.Categories.AnyAsync(c => c.Name == name))
            {
                ModelState.AddModelError("Name", "A category with this name already exists.");
                return View(nameof(Create), model);
            }

            await _context.Categories.AddAsync( new Category { Name = model.Name, Description = model.Description });

            await _context.SaveChangesAsync();
            TempData["Success"] = "Category added successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost , ValidateAntiForgeryToken]
        public async Task <IActionResult> Edit(int id)
        {
            var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();

            EditCategoryVM editCategoryVM = new EditCategoryVM
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description
            };
            return View(editCategoryVM);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(EditCategoryVM model)
        {
            if (!ModelState.IsValid) return View(nameof(Edit),model);
            
            var Exist = await _context.Categories.FindAsync(model.Id);
            if (Exist == null) return NotFound();

            var name = model.Name.Trim(); // NEW: trim
            var takenName = await _context.Categories.AnyAsync(c => c.Name == name && c.Id != model.Id );
            if (takenName)
            {
                ModelState.AddModelError("Name", "A category with this name already exists.");
                return View(nameof(Edit), model);
            }
            Exist.Name = name;
            Exist.Description = model.Description;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Category updated successfully."; 
            return RedirectToAction(nameof(GetById), new {id =Exist.Id});
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();

            if (category.Books.Any())
            {
                TempData["Error"] = "This category has has copies , you cannot delete it";
                return RedirectToAction(nameof(GetById), new { id }); 
            }
            _context.Categories.Remove(category); 
            await _context.SaveChangesAsync();     

            TempData["Success"] = "Category deleted."; 
            return RedirectToAction(nameof(Index));
        }
       
        //display as vm
        private IQueryable<DisplayCategoryVM> CategoriesAsDisplay()
        {
            var categories = _context.Categories
                .Select(c => new DisplayCategoryVM
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    BookCount = c.Books!.Count(b => b.IsDeleted != true)
                });

            return categories;
        }

    }
}
