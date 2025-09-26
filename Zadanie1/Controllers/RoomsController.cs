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
    public class RoomsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public RoomsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Rooms
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var rooms = await _context.Rooms
                .Include(r => r.Images)
                .Where(r => r.UserId == currentUser.Id)
                .ToListAsync();
            return View(rooms);
        }

        // GET: Rooms/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var room = await _context.Rooms
                .Include(r => r.LocationPoints)
                .Include(r => r.Images)
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == currentUser.Id);
            
            if (room == null)
            {
                return NotFound();
            }

            return View(room);
        }

        // GET: Rooms/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Rooms/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Size,Description,MeasurementDate")] Room room, double[] Latitudes, double[] Longitudes, IFormFileCollection images)
        {
            Console.WriteLine($"Create method called. Latitudes count: {Latitudes?.Length ?? 0}, Longitudes count: {Longitudes?.Length ?? 0}");
                
                // Wyświetl wszystkie otrzymane wartości
                if (Latitudes != null)
                {
                    for (int i = 0; i < Latitudes.Length; i++)
                    {
                        Console.WriteLine($"Received Latitude[{i}]: {Latitudes[i]}");
                    }
                }
                
                if (Longitudes != null)
                {
                    for (int i = 0; i < Longitudes.Length; i++)
                    {
                        Console.WriteLine($"Received Longitude[{i}]: {Longitudes[i]}");
                    }
                }
                
                // Tworzenie par współrzędnych - tylko te które mają obie wartości różne od 0
                var validCoordinatePairs = new List<(double lat, double lng)>();
                
                if (Latitudes != null && Longitudes != null)
                {
                    int maxLength = Math.Min(Latitudes.Length, Longitudes.Length);
                    for (int i = 0; i < maxLength; i++)
                    {
                        // Sprawdź czy oba współrzędne są różne od 0 (puste pola w HTML są wysyłane jako 0)
                        if (Latitudes[i] != 0 && Longitudes[i] != 0)
                        {
                            validCoordinatePairs.Add((Latitudes[i], Longitudes[i]));
                            Console.WriteLine($"Valid coordinate pair[{i}]: Lat={Latitudes[i]}, Lng={Longitudes[i]}");
                        }
                    }
                }
                
                Console.WriteLine($"Valid coordinate pairs count: {validCoordinatePairs.Count}");
            
            // Usuwamy walidację dla UserId, User i tablic współrzędnych
            ModelState.Remove("UserId");
            ModelState.Remove("User");
            ModelState.Remove("Latitudes");
            ModelState.Remove("Longitudes");
            
            if (ModelState.IsValid)
            {
                try
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    if (currentUser == null)
                    {
                        return RedirectToAction("Login", "Account", new { area = "Identity" });
                    }
                    
                    room.UserId = currentUser.Id;
                    room.CreatedAt = DateTime.Now;
                    
                    _context.Add(room);
                    await _context.SaveChangesAsync();
                    Console.WriteLine($"Room saved with ID: {room.Id}");
                    
                    // Dodawanie współrzędnych geograficznych
                    if (validCoordinatePairs.Count > 0)
                    {
                        Console.WriteLine($"Processing {validCoordinatePairs.Count} coordinate pairs");
                        for (int i = 0; i < validCoordinatePairs.Count; i++)
                        {
                            var (lat, lng) = validCoordinatePairs[i];
                            Console.WriteLine($"Processing coordinate pair {i}: Lat={lat}, Lng={lng}");
                            
                            var locationPoint = new LocationPoint
                            {
                                Latitude = lat,
                                Longitude = lng,
                                RoomId = room.Id,
                                Name = $"Punkt {i + 1}",
                                CreatedAt = DateTime.Now
                            };
                            _context.LocationPoints.Add(locationPoint);
                            Console.WriteLine($"Added LocationPoint: {locationPoint.Name} at {locationPoint.Latitude}, {locationPoint.Longitude}");
                        }
                        await _context.SaveChangesAsync();
                        Console.WriteLine("LocationPoints saved successfully");
                    }
                    else
                    {
                        Console.WriteLine("No valid coordinate pairs to save");
                    }
                    
                    // Obsługa przesyłania obrazów
                    if (images != null && images.Count > 0)
                    {
                        Console.WriteLine($"Processing {images.Count} uploaded images");
                        var roomImages = await ProcessUploadedFiles(images, room.Id);
                        
                        if (roomImages.Count > 0)
                        {
                            _context.RoomImages.AddRange(roomImages);
                            await _context.SaveChangesAsync();
                            Console.WriteLine($"Saved {roomImages.Count} images successfully");
                        }
                    }
                    
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Błąd podczas tworzenia pokoju: {ex.Message}");
                    ModelState.AddModelError(string.Empty, "Wystąpił błąd podczas zapisywania. Spróbuj ponownie.");
                }
            }
            
            // Dodajemy informacje o błędach walidacji do logów
            foreach (var modelState in ModelState.Values)
            {
                foreach (var error in modelState.Errors)
                {
                    Console.WriteLine($"Błąd walidacji: {error.ErrorMessage}");
                }
            }
            
            return View(room);
        }

        // GET: Rooms/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var room = await _context.Rooms
                .Include(r => r.LocationPoints)
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == currentUser.Id);
            
            if (room == null)
            {
                return NotFound();
            }
            
            return View(room);
        }

        // POST: Rooms/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Size,Description,MeasurementDate")] Room room, 
            double[] Latitudes, double[] Longitudes, IFormFileCollection images)
        {
            Console.WriteLine($"Edit method called. Latitudes count: {Latitudes?.Length ?? 0}, Longitudes count: {Longitudes?.Length ?? 0}");
                
            // Wyświetl wszystkie otrzymane wartości
            if (Latitudes != null)
            {
                for (int i = 0; i < Latitudes.Length; i++)
                {
                    Console.WriteLine($"Received Latitude[{i}]: {Latitudes[i]}");
                }
            }
            
            if (Longitudes != null)
            {
                for (int i = 0; i < Longitudes.Length; i++)
                {
                    Console.WriteLine($"Received Longitude[{i}]: {Longitudes[i]}");
                }
            }
            
            if (id != room.Id)
            {
                return NotFound();
            }

            // Tworzenie par współrzędnych - tylko te które mają obie wartości różne od 0
            var validCoordinatePairs = new List<(double lat, double lng)>();
            
            if (Latitudes != null && Longitudes != null)
            {
                int maxLength = Math.Min(Latitudes.Length, Longitudes.Length);
                for (int i = 0; i < maxLength; i++)
                {
                    // Sprawdź czy oba współrzędne są różne od 0 (puste pola w HTML są wysyłane jako 0)
                    if (Latitudes[i] != 0 && Longitudes[i] != 0)
                    {
                        validCoordinatePairs.Add((Latitudes[i], Longitudes[i]));
                        Console.WriteLine($"Valid coordinate pair[{i}]: Lat={Latitudes[i]}, Lng={Longitudes[i]}");
                    }
                }
            }
            
            Console.WriteLine($"Valid coordinate pairs count: {validCoordinatePairs.Count}");

            // Usuwamy walidację dla UserId, User i tablic współrzędnych
            ModelState.Remove("UserId");
            ModelState.Remove("User");
            ModelState.Remove("Latitudes");
            ModelState.Remove("Longitudes");

            if (ModelState.IsValid)
            {
                try
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    if (currentUser == null)
                    {
                        return RedirectToAction("Login", "Account", new { area = "Identity" });
                    }
                    
                    var existingRoom = await _context.Rooms
                        .Include(r => r.LocationPoints)
                        .FirstOrDefaultAsync(r => r.Id == id && r.UserId == currentUser.Id);
                    
                    if (existingRoom == null)
                    {
                        return NotFound();
                    }

                    // Aktualizacja podstawowych danych pokoju
                    existingRoom.Name = room.Name;
                    existingRoom.Size = room.Size;
                    existingRoom.Description = room.Description;
                    existingRoom.MeasurementDate = room.MeasurementDate;
                    existingRoom.UpdatedAt = DateTime.Now;

                    // Usuń wszystkie istniejące LocationPoints
                    if (existingRoom.LocationPoints != null && existingRoom.LocationPoints.Any())
                    {
                        _context.LocationPoints.RemoveRange(existingRoom.LocationPoints);
                        Console.WriteLine($"Removed {existingRoom.LocationPoints.Count} existing LocationPoints");
                    }

                    _context.Update(existingRoom);
                    await _context.SaveChangesAsync();
                    Console.WriteLine($"Room updated with ID: {existingRoom.Id}");
                    
                    // Dodawanie nowych współrzędnych geograficznych
                    if (validCoordinatePairs.Count > 0)
                    {
                        Console.WriteLine($"Processing {validCoordinatePairs.Count} coordinate pairs");
                        for (int i = 0; i < validCoordinatePairs.Count; i++)
                        {
                            var (lat, lng) = validCoordinatePairs[i];
                            Console.WriteLine($"Processing coordinate pair {i}: Lat={lat}, Lng={lng}");
                            
                            var locationPoint = new LocationPoint
                            {
                                Latitude = lat,
                                Longitude = lng,
                                RoomId = existingRoom.Id,
                                Name = $"Punkt {i + 1}",
                                CreatedAt = DateTime.Now
                            };
                            _context.LocationPoints.Add(locationPoint);
                            Console.WriteLine($"Added LocationPoint: {locationPoint.Name} at {locationPoint.Latitude}, {locationPoint.Longitude}");
                        }
                        await _context.SaveChangesAsync();
                        Console.WriteLine("LocationPoints saved successfully");
                    }
                    else
                    {
                        Console.WriteLine("No valid coordinate pairs to save");
                    }
                    
                    // Obsługa przesyłania nowych obrazów
                    if (images != null && images.Count > 0)
                    {
                        Console.WriteLine($"Processing {images.Count} uploaded images");
                        var roomImages = await ProcessUploadedFiles(images, existingRoom.Id);
                        
                        if (roomImages.Count > 0)
                        {
                            _context.RoomImages.AddRange(roomImages);
                            await _context.SaveChangesAsync();
                            Console.WriteLine($"Saved {roomImages.Count} images successfully");
                        }
                    }
                    
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Błąd podczas edycji pokoju: {ex.Message}");
                    ModelState.AddModelError(string.Empty, "Wystąpił błąd podczas zapisywania. Spróbuj ponownie.");
                }
            }
            
            // Dodajemy informacje o błędach walidacji do logów
            foreach (var modelState in ModelState.Values)
            {
                foreach (var error in modelState.Errors)
                {
                    Console.WriteLine($"Błąd walidacji: {error.ErrorMessage}");
                }
            }
            
            return View(room);
        }

        // GET: Rooms/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var room = await _context.Rooms
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == currentUser.Id);
            
            if (room == null)
            {
                return NotFound();
            }

            return View(room);
        }

        // POST: Rooms/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var room = await _context.Rooms
                .Include(r => r.LocationPoints)
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == currentUser.Id);
            
            if (room == null)
            {
                return NotFound();
            }
            
            // Sprawdzenie czy pokój ma przypisane współrzędne geograficzne (punkty lokacji)
            if (room.LocationPoints != null && room.LocationPoints.Any())
            {
                TempData["ErrorMessage"] = "Nie można usunąć pokoju, ponieważ ma przypisane współrzędne geograficzne. Usuń najpierw wszystkie współrzędne geograficzne.";
                return RedirectToAction(nameof(Delete), new { id = room.Id });
            }
            
            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RoomExists(int id)
        {
            return _context.Rooms.Any(e => e.Id == id);
        }

        private async Task<List<RoomImage>> ProcessUploadedFiles(IFormFileCollection files, int roomId)
        {
            var roomImages = new List<RoomImage>();
            
            if (files != null && files.Count > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                
                // Upewnij się, że folder istnieje
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                foreach (var file in files)
                {
                    if (file.Length > 0)
                    {
                        // Sprawdź czy plik jest obrazem
                        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp" };
                        var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                        
                        if (allowedExtensions.Contains(fileExtension))
                        {
                            // Generuj unikalną nazwę pliku
                            var uniqueFileName = Guid.NewGuid().ToString() + fileExtension;
                            var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                            
                            // Zapisz plik
                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }
                            
                            // Utwórz obiekt RoomImage
                            var roomImage = new RoomImage
                            {
                                FileName = uniqueFileName,
                                FilePath = "/uploads/" + uniqueFileName,
                                OriginalFileName = file.FileName,
                                FileSize = file.Length,
                                ContentType = file.ContentType,
                                UploadedAt = DateTime.Now,
                                RoomId = roomId
                            };
                            
                            roomImages.Add(roomImage);
                        }
                    }
                }
            }
            
            return roomImages;
        }
    }
}