using ContactManager.Data;
using ContactManager.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace ContactManager.Controllers
{
    public class ContactsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ContactsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Contacts
        public async Task<IActionResult> Index()
        {
            var contacts = await _context.Contacts.ToListAsync();
            return View(contacts);
        }

        // POST: Upload CSV
        [HttpPost]
        public async Task<IActionResult> UploadCsv(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "CSV file is required.";
                return RedirectToAction("Index");
            }

            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);

            bool isFirstLine = true;

            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();

                // Пропускаємо перший рядок (заголовок)
                if (isFirstLine)
                {
                    isFirstLine = false;
                    continue;
                }

                var parts = line.Split(',');

                if (parts.Length < 5) continue;

                DateTime.TryParse(parts[1], out var dob);
                bool.TryParse(parts[2], out var married);
                decimal.TryParse(parts[4], out var salary);

                var contact = new Contact
                {
                    Name = parts[0],
                    DateOfBirth = dob,
                    Married = married,
                    Phone = parts[3],
                    Salary = salary
                };

                _context.Contacts.Add(contact);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }




        // AJAX inline update
        [HttpPost]
        public async Task<IActionResult> UpdateField(int id, string field, string value)
        {
            var item = await _context.Contacts.FindAsync(id);
            if (item == null)
                return NotFound();

            var prop = typeof(Contact).GetProperty(field);
            if (prop == null)
                return BadRequest("Invalid property");

            object parsed = value;

            if (prop.PropertyType == typeof(DateTime))
                parsed = DateTime.Parse(value);
            if (prop.PropertyType == typeof(bool))
                parsed = bool.Parse(value);
            if (prop.PropertyType == typeof(decimal))
                parsed = decimal.Parse(value, CultureInfo.InvariantCulture);

            prop.SetValue(item, parsed);
            await _context.SaveChangesAsync();

            return Ok();
        }

        // DELETE
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Contacts.FindAsync(id);
            if (item == null)
                return NotFound();

            _context.Contacts.Remove(item);
            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
