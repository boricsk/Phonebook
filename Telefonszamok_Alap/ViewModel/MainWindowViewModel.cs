using cnTelefonkonyv;
using MaterialDesignColors;
using Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Telefonszamok_Alap.Models;

namespace Telefonszamok_Alap.ViewModel
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {

        #region Interface implementation

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion

        #region WPF Communications

        private ObservableCollection<AllData>? _numberData;
        public ObservableCollection<AllData>? NumberData
        {
            get => _numberData;
            set { _numberData = value; OnPropertyChanged(); }
        }

        private ObservableCollection<AllData>? _filteredNumberData;
        public ObservableCollection<AllData>? FilteredNumberData
        {
            get => _filteredNumberData;
            set { _filteredNumberData = value; OnPropertyChanged(); }
        }

        private AllData? _selectedNumberData;
        public AllData? SelectedNumberData
        {
            get => _selectedNumberData;
            set { _selectedNumberData = value; OnPropertyChanged(); }
        }

        private string? _searchText;
        public string? SearchText
        {
            get => _searchText;
            set 
            {
                if (_searchText != value)
                {
                    _searchText = value;
                    OnPropertyChanged();
                    if (_searchText != null) { PerformSearch(_searchText); }
                }
            }
        }
        #endregion

        #region CommandRelay
        public ICommand DeleteData => new ProjectCommandRelay(_ => DeletingData());
        private void DeletingData()
        {
            if (_selectedNumberData != null)
            {

                using (TelefonkonyvContext db = new TelefonkonyvContext())
                {

                    if (MessageBox.Show($"A kiválasztott elem törlésére készül. {_selectedNumberData.Telefonszam} Biztos benne?", "Törlés", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK)
                    {

                        try
                        {

                            // 1. Telefonszám lekérés
                            var tel = db.enTelefonszamok
                                .FirstOrDefault(t => t.id == _selectedNumberData.Id);

                            if (tel == null)
                                return;

                            int szemelyId = tel.enSzemelyid;

                            // 2. Telefonszám törlés
                            db.enTelefonszamok.Remove(tel);

                            // 3. Van-e még telefonszáma ennek a személynek?
                            bool vanMasTel = db.enTelefonszamok
                                .Any(t => t.enSzemelyid == szemelyId && t.id != tel.id);

                            if (!vanMasTel && szemelyId != 0)
                            {
                                var szemely = db.enSzemelyek.FirstOrDefault(s => s.id == szemelyId);

                                if (szemely != null)
                                {
                                    int helysegId = szemely.enHelysegid;

                                    db.enSzemelyek.Remove(szemely);

                                    // 4. Van-e még személy ebben a helységben?
                                    bool vanMasSzemely = db.enSzemelyek
                                        .Any(s => s.enHelysegid == helysegId && s.id != szemely.id);

                                    if (!vanMasSzemely && helysegId != 0)
                                    {
                                        var helyseg = db.enHelysegek
                                            .FirstOrDefault(h => h.id == helysegId);

                                        if (helyseg != null)
                                        {
                                            db.enHelysegek.Remove(helyseg);
                                        }
                                    }
                                }
                            }


                            db.SaveChanges();
                            MessageBox.Show($"Sikeres törlés", "Törlés", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Hiba történt a törlés alatt! {ex.Message}", "Módosítás", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }


        public ICommand SaveData => new ProjectCommandRelay(_ => SavingData());
        private void SavingData()
        {
            if (_numberData is null) { return; }
            using (TelefonkonyvContext db = new TelefonkonyvContext())
            {
                try
                {
                    var helysegek = db.enHelysegek.ToList();
                    var szemelyek = db.enSzemelyek.ToList();

                    foreach (var item in _numberData)
                    {
                        var helyseg = helysegek
                            .FirstOrDefault(h => h.IRSZ == item.IRSZ && h.Nev == item.HelysegNev);

                        if (helyseg == null)
                        {
                            helyseg = new enHelyseg
                            {
                                IRSZ = item.IRSZ,
                                Nev = item.HelysegNev
                            };

                            db.enHelysegek.Add(helyseg);
                            helysegek.Add(helyseg);
                        }

                        var szemely = szemelyek.FirstOrDefault(s =>
                            s.Vezeteknev == item.Vezeteknev &&
                            s.Utonev == item.Utonev &&
                            s.Lakcim == item.Lakcim &&
                            s.enHelysegid == helyseg.id);

                        if (szemely == null)
                        {
                            szemely = new enSzemely
                            {
                                Vezeteknev = item.Vezeteknev,
                                Utonev = item.Utonev,
                                Lakcim = item.Lakcim,
                                enHelyseg = helyseg
                            };

                            db.enSzemelyek.Add(szemely);
                            szemelyek.Add(szemely);
                            db.SaveChanges();
                        }

                        if (item.Id !=0)
                        {
                            var tel = db.enTelefonszamok.First(t => t.id == item.Id);
                            tel.Szam = item.Telefonszam;
                            tel.enSzemelyid = szemely.id;
                        }
                        else
                        {
                            db.enTelefonszamok.Add(new enTelefonszam
                            {
                                Szam = item.Telefonszam,
                                enSzemelyid = szemely.id
                            });
                        }
                    }

                    db.SaveChanges();
                    MessageBox.Show($"Sikeres módosítás", "Módosítás", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hiba történt a módosítás alatt! {ex.Message}", "Módosítás", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        #endregion


        public MainWindowViewModel()
        {
            SetStartupData();
        }

        #region PrivateMethods
        private void PerformSearch(string search)
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                if (_filteredNumberData != null)
                {
                    NumberData = new ObservableCollection<AllData>(_filteredNumberData);
                }
            }
            else
            {
                if (_filteredNumberData != null)
                {
                    var filtered = _filteredNumberData.Where(
                    s =>
                    (s.Lakcim?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (s.IRSZ?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (s.Vezeteknev?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (s.Telefonszam?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||                    
                    (s.HelysegNev?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||                    
                    (s.Lakcim?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||                    
                    (s.Utonev?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                    ).ToList();

                    NumberData = new ObservableCollection<AllData>(filtered);
                }
            }
        }

        private void SetStartupData()
        {
            _selectedNumberData = new();
            using (TelefonkonyvContext db = new TelefonkonyvContext())
            {    

                _numberData = new ObservableCollection<AllData>(db.enTelefonszamok
                    .Select(t => new AllData
                    {
                        Id = t.id,
                        IRSZ = t.enSzemely.enHelyseg.IRSZ,
                        HelysegNev = t.enSzemely.enHelyseg.Nev,

                        Vezeteknev = t.enSzemely.Vezeteknev,
                        Utonev = t.enSzemely.Utonev,
                        Lakcim = t.enSzemely.Lakcim,

                        Telefonszam = t.Szam
                    }).ToList());
                _filteredNumberData = new ObservableCollection<AllData>(_numberData);
            }
        }
        #endregion
    }
}
