using EventEaseManagement.Data;
using EventEaseManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventEaseManagement.Controllers
{
    public class BookingController : Controller
    {
        private readonly EventEaseContext _context;

        public BookingController(EventEaseContext context)
        {
            _context = context;
        }

        // GET: Booking
        public async Task<IActionResult> Index(
            string searchString,
            int? eventTypeId,
            DateTime? startDate,
            DateTime? endDate,
            bool? availability)
        {
            var bookings = _context.Bookings
                .Include(b => b.Event)
                    
                .Include(b => b.Venue)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                bookings = bookings.Where(b =>
                    (b.Event != null && b.Event.EventName.Contains(searchString)) ||
                    (b.Venue != null && b.Venue.VenueName.Contains(searchString)) ||
                    b.BookingId.ToString().Contains(searchString));
            }

            if (eventTypeId.HasValue)
            {
                bookings = bookings.Where(b =>
                    b.Event != null &&
                    b.Event.EventTypeId == eventTypeId.Value);
            }

            if (startDate.HasValue)
            {
                bookings = bookings.Where(b =>
                    b.BookingDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                bookings = bookings.Where(b =>
                    b.BookingDate <= endDate.Value);
            }

            if (availability.HasValue)
            {
                bookings = bookings.Where(b =>
                    b.Venue != null &&
                    b.Venue.Availability == availability.Value);
            }

            ViewBag.EventTypes = new SelectList(
                _context.EventTypes,
                "EventTypeId",
                "TypeName",
                eventTypeId);

            ViewBag.SelectedAvailability = availability;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            ViewData["CurrentFilter"] = searchString;

            return View(await bookings.ToListAsync());
        }

        // GET: Booking/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null)
                return NotFound();

            return View(booking);
        }

        // GET: Booking/Create
        public IActionResult Create()
        {
            PopulateDropDowns();
            return View();
        }

        // POST: Booking/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("BookingId,EventId,VenueId,BookingDate")] Booking booking)
        {
            bool duplicateBooking = await _context.Bookings
                .AnyAsync(b => b.VenueId == booking.VenueId &&
                               b.BookingDate.Date == booking.BookingDate.Date);

            if (duplicateBooking)
            {
                ModelState.AddModelError(string.Empty,
                    "This venue is already booked for the selected date.");
            }

            if (ModelState.IsValid)
            {
                _context.Add(booking);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Booking created successfully.";
                return RedirectToAction(nameof(Index));
            }

            PopulateDropDowns(booking.EventId, booking.VenueId);
            return View(booking);
        }

        // GET: Booking/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var booking = await _context.Bookings.FindAsync(id);

            if (booking == null)
                return NotFound();

            PopulateDropDowns(booking.EventId, booking.VenueId);
            return View(booking);
        }

        // POST: Booking/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("BookingId,EventId,VenueId,BookingDate")] Booking booking)
        {
            if (id != booking.BookingId)
                return NotFound();

            bool duplicateBooking = await _context.Bookings
                .AnyAsync(b => b.BookingId != booking.BookingId &&
                               b.VenueId == booking.VenueId &&
                               b.BookingDate.Date == booking.BookingDate.Date);

            if (duplicateBooking)
            {
                ModelState.AddModelError(string.Empty,
                    "This venue is already booked for the selected date.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(booking);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Booking updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await BookingExists(booking.BookingId))
                        return NotFound();

                    throw;
                }
            }

            PopulateDropDowns(booking.EventId, booking.VenueId);
            return View(booking);
        }

        // GET: Booking/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null)
                return NotFound();

            return View(booking);
        }

        // POST: Booking/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
                return NotFound();

            TempData["ErrorMessage"] =
                "This booking cannot be deleted because it is already linked to an event and venue.";

            return RedirectToAction(nameof(Index));
        }

        private void PopulateDropDowns(object? selectedEvent = null, object? selectedVenue = null)
        {
            ViewData["EventId"] = new SelectList(
                _context.Events,
                "EventId",
                "EventName",
                selectedEvent);

            ViewData["VenueId"] = new SelectList(
                _context.Venues,
                "VenueId",
                "VenueName",
                selectedVenue);
        }

        private async Task<bool> BookingExists(int id)
        {
            return await _context.Bookings.AnyAsync(e => e.BookingId == id);
        }
    }
}