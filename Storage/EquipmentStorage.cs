using LostTechApi.Models;
using System.Text.Json;

namespace LostTechApi.Storage
{
    public static class EquipmentStorage
    {
        private const string FilePath = "equipment.json";

        public static List<Equipment> Load()
        {
            // Если файла нет, возвращаем пустой список
            if (!File.Exists(FilePath)) return new List<Equipment>();
            // Читаем JSON и восстанавливаем коллекцию
            string json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<List<Equipment>>(json)
                ?? new List<Equipment>();
        }

        public static void Save(List<Equipment> items)
        {
            // Преобразуем коллекцию в форматированный JSON
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(items, options);
            // Записываем изменённые данные в файл
            File.WriteAllText(FilePath, json);
        }

    }
}
