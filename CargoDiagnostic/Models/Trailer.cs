using CommunityToolkit.Mvvm.ComponentModel;

namespace CargoDiagnostic.Models
{
    public class Trailer : ObservableObject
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

        private int _typeTrailerId;
        public int TypeTrailerId
        {
            get => _typeTrailerId;
            set => SetProperty(ref _typeTrailerId, value);
        }

        private string? _typeTrailerTitle;
        public string? TypeTrailerTitle
        {
            get => _typeTrailerTitle;
            set => SetProperty(ref _typeTrailerTitle, value);
        }
    }
}