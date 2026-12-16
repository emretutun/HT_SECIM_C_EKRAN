using System;
using System.Windows.Forms;
using HT_SECIM_C_EKRAN.Core;

namespace HT_SECIM_C_EKRAN
{
    public partial class IlGrubuPaneli : UserControl
    {
        public IlGrubuPaneli()
        {
            InitializeComponent();
            btn_tumu.Click += delegate { TumunuIsaretle(true); };
            btn_temizle.Click += delegate { TumunuIsaretle(false); };
        }

        public string Baslik
        {
            get { return kutu.Text; }
            set { kutu.Text = value; }
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            if (!DesignMode && System.ComponentModel.LicenseManager.UsageMode !=
                System.ComponentModel.LicenseUsageMode.Designtime) return;
            if (liste.Items.Count != 0) return;
            // Yalnızca tasarım yüzeyinde satır yüksekliğini ve işaretleri göster.
            string[] adlar;
            switch (Baslik)
            {
                case "DİĞER": adlar = new[] { "TÜRKİYE GENELİ", "YURTDIŞI", "GÜMRÜK" }; break;
                case "AFET BÖLGELERİ": adlar = new[] { "ADANA", "ADIYAMAN", "DİYARBAKIR", "HATAY" }; break;
                case "BÜYÜK ŞEHİRLER": adlar = new[] { "ANKARA", "ANTALYA", "BURSA", "İSTANBUL", "İZMİR" }; break;
                default: adlar = new[] { "ADANA", "ADIYAMAN", "AFYON", "AĞRI", "AMASYA", "ANKARA" }; break;
            }
            foreach (string ad in adlar) liste.Items.Add(ad, true);
        }

        internal CheckedListBox Liste { get { return liste; } }
        internal NumericUpDown Kota { get { return kota; } }

        internal void Doldur(IlGrubu grup)
        {
            Baslik = grup.Ad + "   (" + grup.Iller.Count + ")";
            kota.Tag = liste.Tag = grup;
            kota.Value = Math.Min(81, Math.Max(0, grup.Kota));
            liste.Items.Clear();
            foreach (IlSatiri satir in grup.Iller)
                liste.Items.Add(satir, satir.Yayin);
        }

        private void TumunuIsaretle(bool sec)
        {
            liste.BeginUpdate();
            try
            {
                for (int i = 0; i < liste.Items.Count; i++)
                    liste.SetItemChecked(i, sec);
            }
            finally { liste.EndUpdate(); }
        }
    }
}
