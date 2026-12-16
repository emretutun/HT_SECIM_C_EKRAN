using HT_SECIM_C_EKRAN.Core;
using HT_SECIM_C_EKRAN.Data;
using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace HT_SECIM_C_EKRAN
{
    public partial class Form1
    {
        private void OperatorPaneliniKur()
        {
            gunluk.Click += delegate {
                lst_log.Visible = !lst_log.Visible;
                gunluk.Text = lst_log.Visible ? "Gizle" : "Günlük";
            };
            btn_ilBul.Click += delegate { IliBul(); };
            ilArama.KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.KeyCode == Keys.Enter) IliBul();
                else if (e.KeyCode == Keys.Escape) ilArama.Clear();
                else return;
                e.SuppressKeyPress = true;
            };
            // Dar pencerede arama kutusu ile açıklamasına birlikte yer aç.
            int aramaGenisligi = ilArama.Width;
            pnl_ilArama.Resize += delegate {
                int w = Math.Max(128, Math.Min(aramaGenisligi, pnl_ilArama.Width - 350));
                ilArama.Left = btn_ilBul.Left - w - 8;
                ilArama.Width = w;
                lbl_ilIpucu.Width = Math.Max(0, ilArama.Left - lbl_ilIpucu.Left - 11);
            };
            SecimiGoster();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData != (Keys.Control | Keys.F)) return base.ProcessCmdKey(ref msg, keyData);
            ilArama.Focus();
            ilArama.SelectAll();
            return true;
        }

        private static string AramaMetni(string s)
        {
            return (s ?? "").Trim().ToUpper(CultureInfo.GetCultureInfo("tr-TR"))
                .Replace('İ','I').Replace('Ğ','G').Replace('Ş','S').Replace('Ü','U').Replace('Ö','O').Replace('Ç','C');
        }

        // Seçili satır ile yayına dahil işareti birbirinden bağımsızdır.
        private void IliBul()
        {
            string sorgu = AramaMetni(ilArama.Text);
            if (sorgu.Length == 0) { ilArama.Focus(); return; }
            int plaka;
            bool sayi = int.TryParse(sorgu, out plaka);
            foreach (CheckedListBox liste in ilKutulari.Values)
            {
                for (int i = 0; i < liste.Items.Count; i++)
                {
                    IlSatiri il = (IlSatiri)liste.Items[i];
                    if (sayi ? il.Plaka != plaka :
                        !AramaMetni(il.Ad).StartsWith(sorgu, StringComparison.Ordinal) &&
                        !AramaMetni(DataService.IlAdi(il.Plaka)).StartsWith(sorgu, StringComparison.Ordinal)) continue;
                    liste.SelectedIndex = i;
                    liste.Focus();
                    SecimiGoster();
                    return;
                }
            }
            foreach (CheckedListBox liste in ilKutulari.Values) liste.ClearSelected();
            SecimiGoster();
            secimOzeti.Text = "İl bulunamadı";
            secimOzeti.ForeColor = Tema.Kirmizi;
            ilArama.Focus();
            ilArama.SelectAll();
        }

        private void SecimiGoster()
        {
            secimOzeti.ForeColor = Tema.Metin;
            foreach (var grup in ilKutulari)
            {
                IlSatiri il = grup.Value.SelectedItem as IlSatiri;
                if (il == null) continue;
                secimOzeti.Text = "SEÇİLİ    " + il.Ad + "    /    " + grup.Key.Ad;
                btn_secilendenDevam.Enabled = btn_secileneGit.Enabled = true;
                return;
            }
            secimOzeti.Text = "Listeden bir il seçin";
            btn_secilendenDevam.Enabled = btn_secileneGit.Enabled = false;
        }
    }
}
