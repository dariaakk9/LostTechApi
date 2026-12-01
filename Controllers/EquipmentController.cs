using LostTechApi.Models;
using LostTechApi.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LostTechApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EquipmentController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(EquipmentStorage.Load());
        }

        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var Equipment = EquipmentStorage.Load().FirstOrDefault(g => g.Id == id);
            if (Equipment == null)
                return NotFound(); 
            return Ok(Equipment);       
        }
        [HttpGet("available")]
        public IActionResult GetAvailable()
        {
            var available = EquipmentStorage.Load()
                .Where(e => !e.IsRented)
                .ToList();

            return Ok(available);
        }
        [HttpGet("rented")]
        public IActionResult GetRented()
        {
            var rented = EquipmentStorage.Load()
                .Where(e => e.IsRented)
                .ToList();

            return Ok(rented);
        }
        [HttpGet("search")]
        public IActionResult SearchByCategory([FromQuery] string category)
        {
            if (string.IsNullOrWhiteSpace(category))
                return BadRequest();

            var result = EquipmentStorage.Load()
                .Where(e => e.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return Ok(result);
        }
        [HttpGet("filter")]
        public IActionResult FilterByPrice([FromQuery] decimal maxPrice)
        {
            var result = EquipmentStorage.Load()
                .Where(e => !e.IsRented && e.PricePerDay <= maxPrice)
                .ToList();

            return Ok(result);
        }

        [HttpPost]
        public IActionResult Create([FromBody] Equipment newEquipment)
        {
            if (newEquipment == null)
                return BadRequest();

            var items = EquipmentStorage.Load();

            if (items.Any(e => e.SerialNumber.Equals(newEquipment.SerialNumber, StringComparison.OrdinalIgnoreCase)))
                return Conflict("Устройство с таким серийным номером уже существует");

            if (newEquipment.Id <= 0 || items.Any(e => e.Id == newEquipment.Id))
            {
                newEquipment.Id = items.Any() ? items.Max(e => e.Id) + 1 : 1;
            }

            items.Add(newEquipment);
            EquipmentStorage.Save(items);

            return CreatedAtAction(nameof(GetById), new { id = newEquipment.Id }, newEquipment);
        }

        [HttpPut("{id:int}")]
        public IActionResult Update(int id, [FromBody] Equipment updatedEquipment)
        {
            if (updatedEquipment == null)
                return BadRequest();

            var items = EquipmentStorage.Load();
            var existing = items.FirstOrDefault(e => e.Id == id);

            if (existing == null)
                return NotFound();

            if (items.Any(e => e.Id != id && e.SerialNumber.Equals(updatedEquipment.SerialNumber, StringComparison.OrdinalIgnoreCase)))
                return Conflict("Серийный номер уже используется другим устройством");

            existing.Title = updatedEquipment.Title;
            existing.Category = updatedEquipment.Category;
            existing.SerialNumber = updatedEquipment.SerialNumber;
            existing.PricePerDay = updatedEquipment.PricePerDay;
            existing.IsRented = updatedEquipment.IsRented;
            existing.Renter = updatedEquipment.IsRented ? updatedEquipment.Renter : string.Empty;
            existing.RentalDays = updatedEquipment.IsRented ? updatedEquipment.RentalDays : 0;

            EquipmentStorage.Save(items);

            return Ok(existing);
        }

        [HttpDelete("{id:int}")]
        public IActionResult Delete(int id)
        {
            var items = EquipmentStorage.Load();
            var existing = items.FirstOrDefault(e => e.Id == id);

            if (existing == null)
                return NotFound();

            items.Remove(existing);
            EquipmentStorage.Save(items);

            return NoContent();
        }

        [HttpPost("{id:int}/rent")]
        public IActionResult Rent(int id, [FromBody] RentRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Renter) || request.Days < 1 || request.Days > 30)
                return BadRequest("Укажите ФИО арендатора и срок аренды от 1 до 30 дней."); 

            var items = EquipmentStorage.Load();
            var equipment = items.FirstOrDefault(e => e.Id == id);

            if (equipment == null)
                return NotFound("Устройство не найдено."); 

            if (equipment.IsRented)
                return Conflict("Устройство уже находится в аренде."); 

            equipment.IsRented = true;
            equipment.Renter = request.Renter;
            equipment.RentalDays = request.Days;

            EquipmentStorage.Save(items);

            return Ok(new
            {
                Title = equipment.Title,
                Renter = equipment.Renter,
                Days = equipment.RentalDays,
                TotalPrice = equipment.PricePerDay * equipment.RentalDays
            }); 
        }

        [HttpPost("{id:int}/return")]
        public IActionResult Return(int id)
        {
            var items = EquipmentStorage.Load();
            var equipment = items.FirstOrDefault(e => e.Id == id);

            if (equipment == null)
                return NotFound("Устройство не найдено."); 

            if (!equipment.IsRented)
                return Conflict("Устройство уже свободно."); 

            equipment.IsRented = false;
            equipment.Renter = "";
            equipment.RentalDays = 0;

            EquipmentStorage.Save(items);

            return Ok(new { Message = $"Устройство «{equipment.Title}» успешно возвращено." }); 
        }

        [HttpGet("statistics")]
        public IActionResult GetStatistics()
        {
            var items = EquipmentStorage.Load();

            var totalCount = items.Count;
            var availableCount = items.Count(e => !e.IsRented);
            var rentedCount = items.Count(e => e.IsRented);

            var averagePrice = items.Any()
                ? items.Average(e => e.PricePerDay)
                : 0;

            var mostExpensiveAvailable = items
                .Where(e => !e.IsRented)
                .OrderByDescending(e => e.PricePerDay)
                .FirstOrDefault()?.Title;

            var totalCurrentRentRevenue = items
                .Where(e => e.IsRented)
                .Sum(e => e.PricePerDay * e.RentalDays);

            return Ok(new
            {
                TotalCount = totalCount,
                AvailableCount = availableCount,
                RentedCount = rentedCount,
                AveragePricePerDay = Math.Round(averagePrice, 2),
                MostExpensiveAvailableTitle = mostExpensiveAvailable,
                TotalCurrentRentRevenue = totalCurrentRentRevenue
            });
        }

    }
}
