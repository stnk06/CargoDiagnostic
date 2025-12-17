using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CargoDiagnostic.Models
{
    public class Order : ObservableObject
    {
        public int Id { get; set; }

        private DateTime _dateOfCreation;
        public DateTime DateOfCreation
        {
            get => _dateOfCreation;
            set => SetProperty(ref _dateOfCreation, value);
        }

        private string _comment = string.Empty;
        public string Comment
        {
            get => _comment;
            set => SetProperty(ref _comment, value);
        }

        private int _statusId;
        public int StatusId
        {
            get => _statusId;
            set => SetProperty(ref _statusId, value);
        }

        private string? _statusTitle;
        public string? StatusTitle
        {
            get => _statusTitle;
            set => SetProperty(ref _statusTitle, value);
        }


        public Car Car { get; set; } = new();
        public Trailer Trailer { get; set; } = new();
        public Client Client { get; set; } = new();
        public Worker? Worker { get; set; }

        public int WorkerId { get; set; }
    }
}