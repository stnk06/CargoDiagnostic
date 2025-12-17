using CommunityToolkit.Mvvm.ComponentModel;

namespace CargoDiagnostic.Models
{
    public abstract class LookupItem : ObservableObject
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;

        public override string ToString() => Title;
    }

    public class Position : LookupItem { }
    public class Status : LookupItem { } 
    public class TypeCar : LookupItem { } 
    public class TypeTrailer : LookupItem { } 
}