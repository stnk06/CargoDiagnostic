using System;
using System.IO;
using System.Text.Json;
using CargoDiagnostic.Models;
using CargoDiagnostic.Services.Interfaces;

namespace CargoDiagnostic.Services.Implementations
{
    public class JsonSettingsService : ISettingsService
    {
        private readonly string _filePath;

        public JsonSettingsService()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CargoDiagnostic");

            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            _filePath = Path.Combine(folder, "user_credentials.json");
        }

        public void SaveCredentials(UserCredentials credentials)
        {
            try
            {
                string json = JsonSerializer.Serialize(credentials);
                File.WriteAllText(_filePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка сохранения настроек: {ex.Message}");
            }
        }

        public UserCredentials? LoadCredentials()
        {
            if (!File.Exists(_filePath)) return null;

            try
            {
                string json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<UserCredentials>(json);
            }
            catch
            {
                return null;
            }
        }

        public void ClearCredentials()
        {
            if (File.Exists(_filePath))
            {
                try
                {
                    File.Delete(_filePath);
                }
                catch { }
            }
        }
    }
}