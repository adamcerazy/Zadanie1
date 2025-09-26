using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Zadanie1.Data;
using Zadanie1.Models;

namespace Zadanie1.Controllers
{
    [Authorize]
    public class LocationPointsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public LocationPointsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: LocationPoints/Create/5 (5 to ID pokoju)
        public async Task<IActionResult> Create(int roomId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var room = await _context.Rooms
                .FirstOrDefaultAsync(r => r.Id == roomId && r.UserId == currentUser.Id);

            if (room == null)
            {
                return NotFound();
            }

            ViewBag.RoomId = roomId;
            ViewBag.RoomName = room.Name;
            return View();
        }

        // POST: LocationPoints/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Latitude,Longitude,Description,RoomId")] LocationPoint locationPoint)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    var room = await _context.Rooms
                        .FirstOrDefaultAsync(r => r.Id == locationPoint.RoomId && r.UserId == currentUser.Id);

                    if (room == null)
                    {
                        return NotFound();
                    }

                    locationPoint.CreatedAt = DateTime.Now;
                    _context.Add(locationPoint);
                    await _context.SaveChangesAsync();
                    return RedirectToAction("Details", "Rooms", new { id = locationPoint.RoomId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "Wystąpił błąd podczas zapisywania. Spróbuj ponownie.");
                }
            }

            ViewBag.RoomId = locationPoint.RoomId;
            var roomName = await _context.Rooms.Where(r => r.Id == locationPoint.RoomId).Select(r => r.Name).FirstOrDefaultAsync();
            ViewBag.RoomName = roomName;
            return View(locationPoint);
        }

        // GET: LocationPoints/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var locationPoint = await _context.LocationPoints
                .Include(lp => lp.Room)
                .FirstOrDefaultAsync(lp => lp.Id == id && lp.Room.UserId == currentUser.Id);

            if (locationPoint == null)
            {
                return NotFound();
            }

            return View(locationPoint);
        }

        // POST: LocationPoints/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var locationPoint = await _context.LocationPoints
                .Include(lp => lp.Room)
                .FirstOrDefaultAsync(lp => lp.Id == id && lp.Room.UserId == currentUser.Id);

            if (locationPoint == null)
            {
                return NotFound();
            }

            int roomId = locationPoint.RoomId;
            
            // Sprawdź ile punktów lokalizacji ma pokój przed usunięciem
            var roomLocationPointsCount = await _context.LocationPoints
                .CountAsync(lp => lp.RoomId == roomId);
            
            _context.LocationPoints.Remove(locationPoint);
            await _context.SaveChangesAsync();
            
            // Jeśli to był ostatni punkt lokalizacji, usuń cały pokój
            if (roomLocationPointsCount == 1) // Był to ostatni punkt
            {
                var room = await _context.Rooms
                    .FirstOrDefaultAsync(r => r.Id == roomId && r.UserId == currentUser.Id);
                
                if (room != null)
                {
                    _context.Rooms.Remove(room);
                    await _context.SaveChangesAsync();
                    
                    // Przekieruj do listy pokoi z komunikatem
                    TempData["Message"] = "Pokój został automatycznie usunięty po usunięciu ostatniego punktu lokalizacji.";
                    return RedirectToAction("Index", "Rooms");
                }
            }
            
            return RedirectToAction("Details", "Rooms", new { id = roomId });
        }
        
        // AJAX: LocationPoints/CreateAjax
        [HttpPost]
        public async Task<IActionResult> CreateAjax([FromBody] LocationPoint locationPoint)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                var room = await _context.Rooms
                    .FirstOrDefaultAsync(r => r.Id == locationPoint.RoomId && r.UserId == currentUser.Id);

                if (room == null)
                {
                    return Json(new { success = false, message = "Pokój nie został znaleziony lub nie masz do niego dostępu." });
                }

                // Walidacja danych
                if (locationPoint.Latitude < -90 || locationPoint.Latitude > 90)
                {
                    return Json(new { success = false, message = "Szerokość geograficzna musi być w zakresie od -90 do 90 stopni." });
                }

                if (locationPoint.Longitude < -180 || locationPoint.Longitude > 180)
                {
                    return Json(new { success = false, message = "Długość geograficzna musi być w zakresie od -180 do 180 stopni." });
                }

                locationPoint.CreatedAt = DateTime.Now;
                _context.Add(locationPoint);
                await _context.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    locationPoint = new {
                        id = locationPoint.Id,
                        latitude = locationPoint.Latitude,
                        longitude = locationPoint.Longitude,
                        name = locationPoint.Name
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd podczas dodawania punktu lokalizacji: {ex.Message}");
                return Json(new { success = false, message = "Wystąpił błąd podczas zapisywania współrzędnych." });
            }
        }

        // AJAX: LocationPoints/DeleteAjax/5
        [HttpPost]
        public async Task<IActionResult> DeleteAjax(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var locationPoint = await _context.LocationPoints
                .Include(lp => lp.Room)
                .FirstOrDefaultAsync(lp => lp.Id == id && lp.Room.UserId == currentUser.Id);

            if (locationPoint == null)
            {
                return Json(new { success = false, message = "Punkt lokalizacji nie został znaleziony." });
            }

            try
            {
                int roomId = locationPoint.RoomId;
                
                // Sprawdź ile punktów lokalizacji ma pokój przed usunięciem
                var roomLocationPointsCount = await _context.LocationPoints
                    .CountAsync(lp => lp.RoomId == roomId);
                
                Console.WriteLine($"Pokój {roomId} ma {roomLocationPointsCount} punktów lokalizacji przed usunięciem");
                
                // Usuń punkt lokalizacji
                _context.LocationPoints.Remove(locationPoint);
                await _context.SaveChangesAsync();
                
                Console.WriteLine($"Usunięto punkt lokalizacji {id}");
                
                // Jeśli to był ostatni punkt lokalizacji, usuń cały pokój
                if (roomLocationPointsCount == 1) // Był to ostatni punkt
                {
                    var room = await _context.Rooms
                        .FirstOrDefaultAsync(r => r.Id == roomId && r.UserId == currentUser.Id);
                    
                    if (room != null)
                    {
                        _context.Rooms.Remove(room);
                        await _context.SaveChangesAsync();
                        Console.WriteLine($"Automatycznie usunięto pokój {roomId} po usunięciu ostatniego punktu lokalizacji");
                        
                        return Json(new { 
                            success = true, 
                            roomDeleted = true, 
                            message = "Usunięto ostatni punkt lokalizacji. Pokój został automatycznie usunięty." 
                        });
                    }
                }
                
                return Json(new { success = true, roomDeleted = false });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Błąd podczas usuwania punktu lokalizacji: {ex.Message}");
                return Json(new { success = false, message = "Wystąpił błąd podczas usuwania punktu." });
            }
        }
    }
}