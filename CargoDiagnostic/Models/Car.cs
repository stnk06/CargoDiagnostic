using CommunityToolkit.Mvvm.ComponentModel;

namespace CargoDiagnostic.Models
{
    public class Car : ObservableObject
    {
        public int Id { get; set; }

        private string _brand = string.Empty;
        public string Brand
        {
            get => _brand;
            set => SetProperty(ref _brand, value);
        }

        private string _model = string.Empty;
        public string Model
        {
            get => _model;
            set => SetProperty(ref _model, value);
        }

        private int _year;
        public int Year
        {
            get => _year;
            set => SetProperty(ref _year, value);
        }

        private string _vin = string.Empty;
        public string Vin
        {
            get => _vin;
            set => SetProperty(ref _vin, value);
        }

        private string _numPlate = string.Empty;
        public string NumPlate
        {
            get => _numPlate;
            set => SetProperty(ref _numPlate, value);
        }

        private int _typeCarId;
        public int TypeCarId
        {
            get => _typeCarId;
            set => SetProperty(ref _typeCarId, value);
        }

        private string? _typeCarTitle;
        public string? TypeCarTitle
        {
            get => _typeCarTitle;
            set => SetProperty(ref _typeCarTitle, value);
        }
    }
}