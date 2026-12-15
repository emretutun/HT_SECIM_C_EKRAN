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
        private readonly TextBox ilArama = new TextBox { Name = "ilArama" };
        private readonly Label secimOzeti = new Label();
        private readonly Label akisDurumu = new Label();

        private void OperatorPaneliniKur()
        {
            Text = "HT SEÇİM   /   C Ekranı";
            SuspendLayout();
            pnl_sol.Width = pnl_sag.Width = 340;
            lst_log.Visible = false;
            lst_log.Height = 118;
            UstCubuguKur();
            DurumPaneliniKur();
            IlAramasiniKur();
            ResumeLayout(true);
        }

        private void UstCubuguKur()
        {
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 66, BackColor = Color.FromArgb(14, 28, 47) };
            bar.Controls.Add(new Label {
                Text = "HT", BackColor = Tema.Kirmizi, ForeColor = Color.White,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(14, 13, 46, 40)
            });
            bar.Controls.Add(new Label {
                Text = "SEÇİM\nC EKRANI", ForeColor = Color.White, Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft, Bounds = new Rectangle(67, 10, 80, 46)
            });

            // Var olan kontrolleri taşı. Tüm komutlar aynı olaylardan geçer.
            foreach (Control c in new Control[] { lbl_onair, lbl_durum, lbl_veri, btn_hazirla, btn_ver, btn_al })
            {
                c.Dock = DockStyle.None;
                c.Font = new Font("Segoe UI", c == lbl_veri ? 9F : 10F, FontStyle.Bold);
                bar.Controls.Add(c);
            }
            lbl_veri.AutoEllipsis = lbl_onair.AutoEllipsis = true;
            lbl_veri.ForeColor = lbl_onair.ForeColor = lbl_durum.ForeColor = Color.White;
            pnl_yayin.Visible = false;
            Button gunluk = new Button { Text = "Günlük", ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            gunluk.FlatAppearance.BorderColor = Tema.Notr;
            gunluk.FlatAppearance.MouseOverBackColor = Tema.Notr;
            gunluk.Click += delegate {
                lst_log.Visible = !lst_log.Visible;
                gunluk.Text = lst_log.Visible ? "Gizle" : "Günlük";
            };
            bar.Controls.Add(gunluk);
            bar.Resize += delegate {
                int x = bar.Width - 866;
                lbl_onair.SetBounds(154, 13, Math.Max(100, x - 166), 40);
                lbl_durum.SetBounds(x, 13, 138, 40);
                lbl_veri.SetBounds(x + 148, 13, 220, 40);
                gunluk.SetBounds(x + 378, 13, 76, 40);
                btn_hazirla.SetBounds(x + 480, 10, 126, 46);
                btn_ver.SetBounds(x + 616, 10, 112, 46);
                btn_al.SetBounds(x + 740, 10, 112, 46);
            };
            Controls.Add(bar);
            bar.SendToBack();
        }

        private void DurumPaneliniKur()
        {
            grp_durum.Text = "ŞERİT DURUMU";
            grp_durum.SetBounds(10, 8, 308, 174);
            Label[] durumlar = { lbl_ustDurum, lbl_altDurum, lbl_solDurum };
            Button[] atla = { btn_ustAtla, btn_altAtla, btn_solAtla };
            for (int i = 0; i < atla.Length; i++)
            {
                durumlar[i].SetBounds(12, 24 + 48 * i, 208, 42);
                durumlar[i].Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                durumlar[i].Padding = new Padding(7, 0, 0, 0);
                durumlar[i].AutoEllipsis = true;
                atla[i].SetBounds(228, 24 + 48 * i, 68, 42);
                atla[i].Font = durumlar[i].Font;
            }
            grp_baglanti.SetBounds(10, 190, 308, 170);
            chk_ac.Top = chk_hb.Top = 54;
            chk_ac.Text = "Otomatik bağlan";
            chk_hb.Text = "Nabız kontrolü";
            btn_sahneVer.Top = btn_oku.Top = 80;
            lbl_indeks.Top = 111;
            lbl_sahne.Top = 131;
            lbl_sahne.AutoEllipsis = true;
            grp_secimKutu.SetBounds(10, 368, 308, 90);
            grp_yayinSecenek.SetBounds(10, 466, 308, 136);
        }

        private void IlAramasiniKur()
        {
            Panel arama = new Panel { Dock = DockStyle.Top, Height = 54 };
            Label baslik = new Label {
                Text = "İL AKIŞI", ForeColor = Tema.Metin, Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft, Bounds = new Rectangle(6, 8, 90, 36)
            };
            Label ipucu = new Label {
                Text = "İl adı veya plaka   ·   Ctrl+F", ForeColor = Tema.SolukMetin,
                Font = new Font("Segoe UI", 9F), TextAlign = ContentAlignment.MiddleRight
            };
            ilArama.AccessibleName = "İl adı veya plaka";
            ilArama.Font = new Font("Segoe UI", 11F);
            ilArama.BorderStyle = BorderStyle.FixedSingle;
            Button bul = new Button { Text = "BUL", Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            Tema.RenkliDugme(bul, Tema.Baslik, Color.White);
            bul.Click += delegate { IliBul(); };
            ilArama.KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.KeyCode == Keys.Enter) IliBul();
                else if (e.KeyCode == Keys.Escape) ilArama.Clear();
                else return;
                e.SuppressKeyPress = true;
            };
            arama.Controls.AddRange(new Control[] { baslik, ipucu, ilArama, bul });
            arama.Resize += delegate {
                int genislik = Math.Max(128, Math.Min(290, arama.Width - 350));
                int x = arama.Width - genislik - 86;
                ipucu.SetBounds(93, 9, Math.Max(0, x - 104), 34);
                ilArama.SetBounds(x, 14, genislik, 26);
                bul.SetBounds(arama.Width - 78, 10, 72, 34);
            };
            pnl_orta.Controls.Add(arama);
            arama.SendToBack();

            pnl_ilDugme.Height = 88;
            secimOzeti.AutoEllipsis = true;
            secimOzeti.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            secimOzeti.TextAlign = ContentAlignment.MiddleLeft;
            akisDurumu.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            akisDurumu.TextAlign = ContentAlignment.MiddleRight;
            pnl_ilDugme.Controls.AddRange(new Control[] { secimOzeti, akisDurumu });
            btn_secileneGit.Text = "İLİ SABİTLE";
            btn_devam.Text = "DEVAM ET";
            Tema.RenkliDugme(btn_secilendenDevam, Tema.Baslik, Color.White);
            btn_secilendenDevam.Font = btn_secileneGit.Font = btn_devam.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            pnl_ilDugme.Resize += delegate {
                int w = pnl_ilDugme.Width;
                int b = Math.Max(100, (w - 66) / 3);
                secimOzeti.SetBounds(6, 0, Math.Max(10, w - 169), 34);
                akisDurumu.SetBounds(w - 160, 0, 154, 34);
                btn_secilendenDevam.SetBounds(6, 36, w - 28 - 2 * b, 40);
                btn_secileneGit.SetBounds(w - 14 - 2 * b, 36, b, 40);
                btn_devam.SetBounds(w - 6 - b, 36, b, 40);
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
