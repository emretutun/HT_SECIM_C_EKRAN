using HT_SECIM_C_EKRAN.Core;
using HT_SECIM_C_EKRAN.Data;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HT_SECIM_C_EKRAN
{
    /// <summary>
    /// C ekrani kontrol uygulamasi.
    ///
    /// Reji uygulamasindan farki: burada tek bir sahne var ve 24 saat
    /// yayinda duruyor. Sahne yuklenip dusurulmuyor; uygulama uzerine
    /// yaziyor ve donus animasyonlarini zamaninda tetikliyor.
    ///
    /// Uc serit (ALT / UST / SOL) birbirinden bagimsiz doner; isi
    /// DonusMotoru yuruyor. Buradaki arayuz yalnizca secenekleri
    /// topluyor, seritleri ekrana verip aliyor ve ne gosterildigini
    /// yaziyor.
    ///
    /// Il grubu kutulari CALISMA ANINDA olusturuluyor: gruplar "iller"
    /// dosyasindan geliyor, sayilari sabit degil.
    /// </summary>
    public partial class Form1 : Form
    {
        private readonly VizEngine engine = new VizEngine();
        private readonly SahneSurucu sahne;
        private readonly DonusMotoru motor;

        /// <summary> Grup -> o grubun liste kutusu. Secili ili bulmak icin. </summary>
        private readonly Dictionary<IlGrubu, CheckedListBox> ilKutulari =
            new Dictionary<IlGrubu, CheckedListBox>();

        /// <summary>
        /// Arayuz kendi kendini tetiklemesin diye. Secenekler kutulara
        /// yazilirken her kutu bir "degisti" olayi firlatiyor; bu bayrak
        /// acikken o olaylar yok sayiliyor.
        /// </summary>
        private bool kutulariDolduruyor;

        public Form1()
        {
            InitializeComponent();
            TemayiUygula();

            sahne = new SahneSurucu(engine);
            motor = new DonusMotoru(sahne);
            OperatorPaneliniKur();
        }

        #region Form olaylari

        private void Form1_Load(object sender, EventArgs e)
        {
            CLog.DebugMode = true;
            CLog.OnLogWritten += CLog_OnLogWritten;
            LogKonsolunuKur();

            CLog.Log("UYGULAMA BASLADI", Application.ProductVersion);

            EngineRepository.Load();
            SahneAyarlari.Load();
            ApiAyarlari.Load();
            CEkranSecenekleri.Load();

            VeriyiIlkYukle();
            EngineleriYukle();

            // Il gruplari il ADLARINI veriden aliyor, veriden sonra kurulmali.
            IlAdlari.Load();
            CEkranGorselleri.Load();
            IlGruplari.Load();
            IlGruplari.KotalariOku();
            IlKutulariniKur();

            // SIRA ONEMLI: once secenekler kutulara yazilmali.
            // SecimleriYukle sonunda KutulardanOku cagiriyor; kutular
            // doldurulmamis olsaydi bos arayuz ayar dosyasinin uzerine
            // yazar ve butun AKTIF kutulari kapali gelirdi.
            SecenekleriKutularaYaz();
            SecimleriYukle();
            OlaylariBagla();

            lbl_sahne.Text = SahneAyarlari.Layer + "\n" + SahneAyarlari.SahneYolu;

            VeriKaynaginiKur();
            NabziKur();
            DurumuTazele();

            // AC isaretliyse ilk nabiz tikini beklemeden baglaniliyor.
            if (CEkranSecenekleri.OtomatikBaglan) OtomatikBaglan();
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            logZamanlayici.Stop();
            nabizCalisiyor = false;
            if (nabizZamanlayici != null) nabizZamanlayici.Dispose();

            VeriKaynagi.Durdur();

            // Seritler ekrandan aliniyor; yoksa sahnede son sayfa donmus
            // halde kalir ve 24 saat oyle durur.
            motor.Al();

            CEkranSecenekleri.Kaydet();
            IlGruplari.Kaydet();

            engine.Disconnect();
            CLog.Log("UYGULAMA KAPANDI");
            CLog.Kapat();
        }

        /// <summary>
        /// Renkler Tema'dan geliyor. Yerlesim Designer'da; burada yalnizca
        /// boya. VER / AL / HAZIRLA anlamli renkte, geri kalan dugmeler
        /// sade.
        /// </summary>
        private void TemayiUygula()
        {
            Tema.Uygula(this);

            Tema.RenkliDugme(btn_ver,     Tema.Yesil,   Color.White);
            Tema.RenkliDugme(btn_al,      Tema.Kirmizi, Color.White);
            Tema.RenkliDugme(btn_hazirla, Tema.Sari,    Tema.Metin);

            lbl_yasak.ForeColor = Tema.Kirmizi;
            lbl_onair.BackColor = Tema.Notr;
            pnl_yayin.BackColor = Tema.Zemin;
        }

        private void OlaylariBagla()
        {
            btn_baglan.Click   += Baglan_Click;
            btn_sahneVer.Click += SahneVer_Click;
            btn_oku.Click      += Oku_Click;

            btn_hazirla.Click += delegate { motor.Hazirla(); DurumuTazele(); };
            btn_ver.Click     += Ver_Click;
            btn_al.Click      += delegate { motor.Al(); DurumuTazele(); };

            btn_altAtla.Click += delegate { motor.Alt.Atla(); };
            btn_ustAtla.Click += delegate { motor.Ust.Atla(); };
            btn_solAtla.Click += delegate { motor.Sol.Atla(); };

            btn_secilendenDevam.Click += SecilendenDevam_Click;
            btn_secileneGit.Click     += SecileneGit_Click;
            btn_devam.Click           += Devam_Click;

            engine.OnConnected    += Engine_OnConnected;
            engine.OnDisconnected += Engine_OnDisconnected;

            motor.OnSayfaDegisti += Motor_OnSayfaDegisti;

            // Butun secenek kutulari ayni ele gidiyor: kutulari oku,
            // sayfa listelerini yeniden kur, gostergeyi tazele.
            EventHandler degisti = Secenek_Degisti;

            chk_ustAktif.CheckedChanged     += degisti;
            num_ustSure1.ValueChanged       += degisti;
            num_ustSure2.ValueChanged       += degisti;
            chk_ustIkinci.CheckedChanged    += degisti;
            chk_ustDiger.CheckedChanged     += degisti;
            rad_oyOrani.CheckedChanged      += degisti;
            rad_mvOran.CheckedChanged       += degisti;
            chk_mvSayisi.CheckedChanged     += degisti;
            rad_baslikAss.CheckedChanged    += degisti;
            rad_baslikKo.CheckedChanged     += degisti;
            rad_baslikYok.CheckedChanged    += degisti;
            chk_ittifakAktif.CheckedChanged += degisti;
            rad_ilk2.CheckedChanged         += degisti;
            rad_ikiArtiIki.CheckedChanged   += degisti;
            rad_ilk3.CheckedChanged         += degisti;
            rad_ikiArtiUc.CheckedChanged    += degisti;
            chk_kaynak.CheckedChanged       += degisti;
            txt_kaynak.TextChanged          += degisti;

            chk_solAktif.CheckedChanged  += degisti;
            chk_ciftHane.CheckedChanged  += degisti;
            rad_sol2Aday.CheckedChanged  += degisti;
            rad_sol3Aday.CheckedChanged  += degisti;
            rad_solDongu.CheckedChanged  += degisti;
            num_solSure1.ValueChanged    += degisti;
            num_solSure2.ValueChanged    += degisti;

            chk_altAktif.CheckedChanged += degisti;
            num_altSure.ValueChanged    += degisti;

            rad_yasakYok.CheckedChanged     += Yasak_Degisti;
            rad_yasakOran.CheckedChanged    += Yasak_Degisti;
            rad_yasakHepsi.CheckedChanged   += Yasak_Degisti;
            chk_acilanSandik.CheckedChanged += Yasak_Degisti;

            cmb_cb.SelectedIndexChanged += Secim_Degisti;
            cmb_mv.SelectedIndexChanged += Secim_Degisti;
        }

        #endregion

        #region Secenekler

        /// <summary> Ayar dosyasindan okunan secenekleri kutulara yansitir. </summary>
        private void SecenekleriKutularaYaz()
        {
            kutulariDolduruyor = true;

            try
            {
                chk_ustAktif.Checked  = CEkranSecenekleri.UstAktif;
                num_ustSure1.Value    = CEkranSecenekleri.UstSure1;
                num_ustSure2.Value    = CEkranSecenekleri.UstSure2;
                chk_ustIkinci.Checked = CEkranSecenekleri.UstIkinciSayfa;
                chk_ustDiger.Checked  = CEkranSecenekleri.UstDigerSatiri;

                rad_oyOrani.Checked = (CEkranSecenekleri.UstMod == UstGosterim.OyOrani);
                rad_mvOran.Checked  = (CEkranSecenekleri.UstMod == UstGosterim.MvVeOran);

                rad_baslikAss.Checked = (CEkranSecenekleri.UstBaslik == UstBaslikKutusu.AcilanSandik);
                rad_baslikKo.Checked  = (CEkranSecenekleri.UstBaslik == UstBaslikKutusu.Katilim);
                rad_baslikYok.Checked = (CEkranSecenekleri.UstBaslik == UstBaslikKutusu.Yok);

                chk_mvSayisi.Checked     = CEkranSecenekleri.UstMvSayisi;
                chk_ittifakAktif.Checked = CEkranSecenekleri.IttifakAktif;

                rad_ilk2.Checked       = (CEkranSecenekleri.Ittifak == IttifakModu.Ilk2);
                rad_ikiArtiIki.Checked = (CEkranSecenekleri.Ittifak == IttifakModu.IkiArtiIki);
                rad_ilk3.Checked       = (CEkranSecenekleri.Ittifak == IttifakModu.Ilk3);
                rad_ikiArtiUc.Checked  = (CEkranSecenekleri.Ittifak == IttifakModu.IkiArtiUc);

                chk_kaynak.Checked = CEkranSecenekleri.KaynakGoster;
                txt_kaynak.Text    = CEkranSecenekleri.KaynakAd;

                chk_solAktif.Checked = CEkranSecenekleri.SolAktif;
                chk_ciftHane.Checked = CEkranSecenekleri.CiftHane;

                rad_sol2Aday.Checked = (CEkranSecenekleri.Sol == SolModu.Ilk2Aday);
                rad_sol3Aday.Checked = (CEkranSecenekleri.Sol == SolModu.Ilk3Aday);
                rad_solDongu.Checked = (CEkranSecenekleri.Sol == SolModu.IkiArtiIki);

                num_solSure1.Value = CEkranSecenekleri.SolSure1;
                num_solSure2.Value = CEkranSecenekleri.SolSure2;

                chk_altAktif.Checked = CEkranSecenekleri.AltAktif;
                num_altSure.Value    = CEkranSecenekleri.AltSure;

                rad_yasakYok.Checked   = (CEkranSecenekleri.Yasak == YasakDuzeyi.Yok);
                rad_yasakOran.Checked  = (CEkranSecenekleri.Yasak == YasakDuzeyi.Oranlar);
                rad_yasakHepsi.Checked = (CEkranSecenekleri.Yasak == YasakDuzeyi.HerSey);

                chk_ac.Checked = CEkranSecenekleri.OtomatikBaglan;
                chk_hb.Checked = CEkranSecenekleri.Nabiz;
                chk_acilanSandik.Checked = CEkranSecenekleri.AcilanSandikGoster;
            }
            finally
            {
                kutulariDolduruyor = false;
            }
        }

        /// <summary> Kutulardaki degerleri secenek nesnesine tasir. </summary>
        private void KutulardanOku()
        {
            CEkranSecenekleri.UstAktif       = chk_ustAktif.Checked;
            CEkranSecenekleri.UstSure1       = (int)num_ustSure1.Value;
            CEkranSecenekleri.UstSure2       = (int)num_ustSure2.Value;
            CEkranSecenekleri.UstIkinciSayfa = chk_ustIkinci.Checked;
            CEkranSecenekleri.UstDigerSatiri = chk_ustDiger.Checked;

            CEkranSecenekleri.UstMod = rad_mvOran.Checked
                ? UstGosterim.MvVeOran : UstGosterim.OyOrani;

            if (rad_baslikKo.Checked)       CEkranSecenekleri.UstBaslik = UstBaslikKutusu.Katilim;
            else if (rad_baslikYok.Checked) CEkranSecenekleri.UstBaslik = UstBaslikKutusu.Yok;
            else                            CEkranSecenekleri.UstBaslik = UstBaslikKutusu.AcilanSandik;

            CEkranSecenekleri.UstMvSayisi  = chk_mvSayisi.Checked;
            CEkranSecenekleri.IttifakAktif = chk_ittifakAktif.Checked;

            if (rad_ilk2.Checked)            CEkranSecenekleri.Ittifak = IttifakModu.Ilk2;
            else if (rad_ikiArtiIki.Checked) CEkranSecenekleri.Ittifak = IttifakModu.IkiArtiIki;
            else if (rad_ilk3.Checked)       CEkranSecenekleri.Ittifak = IttifakModu.Ilk3;
            else                             CEkranSecenekleri.Ittifak = IttifakModu.IkiArtiUc;

            CEkranSecenekleri.KaynakGoster = chk_kaynak.Checked;
            CEkranSecenekleri.KaynakAd     = txt_kaynak.Text.Trim();

            CEkranSecenekleri.SolAktif = chk_solAktif.Checked;
            CEkranSecenekleri.CiftHane = chk_ciftHane.Checked;

            if (rad_sol2Aday.Checked)      CEkranSecenekleri.Sol = SolModu.Ilk2Aday;
            else if (rad_sol3Aday.Checked) CEkranSecenekleri.Sol = SolModu.Ilk3Aday;
            else                           CEkranSecenekleri.Sol = SolModu.IkiArtiIki;

            CEkranSecenekleri.SolSure1 = (int)num_solSure1.Value;
            CEkranSecenekleri.SolSure2 = (int)num_solSure2.Value;

            CEkranSecenekleri.AltAktif = chk_altAktif.Checked;
            CEkranSecenekleri.AltSure  = (int)num_altSure.Value;

            if (rad_yasakHepsi.Checked)     CEkranSecenekleri.Yasak = YasakDuzeyi.HerSey;
            else if (rad_yasakOran.Checked) CEkranSecenekleri.Yasak = YasakDuzeyi.Oranlar;
            else                            CEkranSecenekleri.Yasak = YasakDuzeyi.Yok;

            CEkranSecenekleri.OtomatikBaglan = chk_ac.Checked;
            CEkranSecenekleri.Nabiz          = chk_hb.Checked;
            CEkranSecenekleri.AcilanSandikGoster = chk_acilanSandik.Checked;

            Secim cb = cmb_cb.SelectedItem as Secim;
            Secim mv = cmb_mv.SelectedItem as Secim;

            // Kutu bossa (veri henuz gelmedi) ayar dosyasindaki secim
            // korunuyor; yoksa "" yazilir, kapanista kaydedilir ve
            // operatorun sectigi secim kaybolurdu.
            if (cmb_cb.Items.Count > 0) CEkranSecenekleri.SecimCB = cb == null ? "" : cb.Kod;
            if (cmb_mv.Items.Count > 0) CEkranSecenekleri.SecimMV = mv == null ? "" : mv.Kod;
        }

        /// <summary>
        /// Bir secenek degisti.
        ///
        /// Sayfa listeleri yeniden kuruluyor ama EKRANA DOKUNULMUYOR:
        /// degisiklik bir sonraki sayfa gecisinde yuruyor. Yayin
        /// sirasinda bir kutuya basildiginda goruntunun aninda sicramasi
        /// istenmez.
        /// </summary>
        private void Secenek_Degisti(object sender, EventArgs e)
        {
            if (kutulariDolduruyor) return;

            KutulardanOku();
            motor.SayfalariKur();
            motor.AyarlariUygula();

            DurumuTazele();
        }

        /// <summary>
        /// Yasak modu ve acilan sandik secenegi EKRANI HEMEN degistirir.
        /// Yasak basladiginda sayilarin bir sonraki sayfa gecisini
        /// beklemeden kaybolmasi gerekiyor.
        /// </summary>
        private void Yasak_Degisti(object sender, EventArgs e)
        {
            if (kutulariDolduruyor) return;

            KutulardanOku();

            CLog.Log("YASAK MODU", CEkranSecenekleri.Yasak.ToString());

            foreach (Serit s in motor.Seritler) s.Tazele();

            DurumuTazele();
        }

        private void Secim_Degisti(object sender, EventArgs e)
        {
            if (kutulariDolduruyor) return;

            KutulardanOku();
            motor.AyarlariUygula();

            foreach (Serit s in motor.Seritler) s.Tazele();
        }

        /// <summary>
        /// Secim listelerini doldurur.
        ///
        /// Ayar dosyasinda bir kod yaziyorsa o secilir; yoksa her tipin
        /// EN YENI secimi one gelir. Uygulama ilk kez calistirildiginda
        /// operatorun liste karistirmasina gerek kalmasin diye.
        /// </summary>
        private void SecimleriYukle()
        {
            kutulariDolduruyor = true;

            try
            {
                cmb_cb.Items.Clear();
                cmb_mv.Items.Clear();

                Secim enYeniCB = null;
                Secim enYeniMV = null;

                foreach (Secim s in DataService.Veri.Secimler)
                {
                    if (s.IsCB)
                    {
                        cmb_cb.Items.Add(s);
                        if (enYeniCB == null || s.Yil > enYeniCB.Yil) enYeniCB = s;
                    }
                    else
                    {
                        cmb_mv.Items.Add(s);
                        if (enYeniMV == null || s.Yil > enYeniMV.Yil) enYeniMV = s;
                    }
                }

                Sec(cmb_cb, CEkranSecenekleri.SecimCB, enYeniCB);
                Sec(cmb_mv, CEkranSecenekleri.SecimMV, enYeniMV);
            }
            finally
            {
                kutulariDolduruyor = false;
            }

            KutulardanOku();
            motor.AyarlariUygula();
        }

        private static void Sec(ComboBox kutu, string kod, Secim varsayilan)
        {
            foreach (object oge in kutu.Items)
            {
                Secim s = oge as Secim;
                if (s != null && s.Kod == kod)
                {
                    kutu.SelectedItem = s;
                    return;
                }
            }

            if (varsayilan != null) kutu.SelectedItem = varsayilan;
            else if (kutu.Items.Count > 0) kutu.SelectedIndex = 0;
        }

        #endregion

        #region Il gruplari

        /// <summary>
        /// Il grubu kutularini olusturur.
        ///
        /// Gruplar "iller" dosyasindan geldigi icin sayilari sabit degil;
        /// kutular yan yana esit genislikte dagitiliyor. Designer'a sabit
        /// dort kutu koymak dosyaya yeni grup eklenince ise yaramazdi.
        /// </summary>
        private void IlKutulariniKur()
        {
            while (pnl_iller.Controls.Count > 0) pnl_iller.Controls[0].Dispose();
            ilKutulari.Clear();
            SecimiGoster();

            List<IlGrubu> gruplar = IlGruplari.Gruplar;
            if (gruplar.Count == 0) return;

            // Gruplar esit genislikte sutunlara dagitiliyor. Elle
            // koordinat vermek yerine TableLayoutPanel kullaniliyor:
            // grup sayisi "iller" dosyasina gore degisiyor ve pencere
            // yeniden boyutlandiginda sutunlarin da buyumesi gerekiyor.
            TableLayoutPanel tablo = new TableLayoutPanel();
            pnl_iller.AutoScroll = true;
            pnl_iller.AutoScrollMinSize = new Size(gruplar.Count * 148 + pnl_iller.Padding.Horizontal, 0);
            tablo.Dock = DockStyle.Fill;

            tablo.ColumnCount = gruplar.Count;
            tablo.RowCount = 1;

            foreach (IlGrubu grup in gruplar)
            {
                tablo.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 100f / gruplar.Count));

                tablo.Controls.Add(GrupKutusu(grup));
            }

            pnl_iller.Controls.Add(tablo);

            // Kutular calisma aninda olustu; form acilirken uygulanan
            // tema onlara ulasmadi.
            Tema.Uygula(tablo);
        }

        /// <summary>
        /// Bir il grubunun kutusu: ustte kota, ortada il listesi,
        /// altta toplu secim dugmeleri. Hepsi Dock ile yerlesiyor,
        /// pencere buyudugunde liste de buyuyor.
        /// </summary>
        private Control GrupKutusu(IlGrubu grup)
        {
            GroupBox kutu = new GroupBox();
            kutu.Text = grup.Ad + "   (" + grup.Iller.Count + ")";
            kutu.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            kutu.Dock = DockStyle.Fill;
            kutu.Margin = new Padding(3);
            kutu.Padding = new Padding(6, 4, 6, 6);

            CheckedListBox liste = new CheckedListBox();
            // Tek tik yalnizca SECER, isareti degistirmez. Onceden tek tik
            // isareti de ceviriyordu: operator "bu ilden devam et" icin ile
            // tiklayinca il yayindan cikiyor ve donus o ili atliyordu.
            // Isaret, secili satira ikinci tikla ya da bosluk tusuyla degisir.
            liste.CheckOnClick = false;
            liste.Dock = DockStyle.Fill;
            liste.Font = new Font("Segoe UI", 10F);
            liste.IntegralHeight = false;
            liste.Tag = grup;
            liste.ItemCheck += IlKutusu_ItemCheck;
            liste.SelectedIndexChanged += IlKutusu_SecimDegisti;

            foreach (IlSatiri satir in grup.Iller)
                liste.Items.Add(satir, satir.Yayin);

            ilKutulari[grup] = liste;

            // Dock siralamasi: once Fill eklenir, Top ve Bottom sonra;
            // boylece liste ikisinin arasinda kalir.
            kutu.Controls.Add(liste);
            kutu.Controls.Add(DugmeSeridi(grup));
            kutu.Controls.Add(KotaSeridi(grup));

            return kutu;
        }

        private Control KotaSeridi(IlGrubu grup)
        {
            Panel serit = new Panel();
            serit.Dock = DockStyle.Top;
            serit.Height = 28;

            Label lbl = new Label();
            lbl.Text = "Peş peşe";
            lbl.Font = new Font("Segoe UI", 8.25F);
            lbl.Location = new Point(2, 6);
            lbl.Size = new Size(64, 16);

            NumericUpDown kota = new NumericUpDown();
            kota.Minimum = 0;
            kota.Maximum = 81;
            kota.Value = Math.Min(81, Math.Max(0, grup.Kota));
            kota.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            kota.Location = new Point(66, 2);
            kota.Size = new Size(54, 23);
            kota.Tag = grup;
            kota.ValueChanged += Kota_Degisti;

            serit.Controls.Add(lbl);
            serit.Controls.Add(kota);

            return serit;
        }

        private Control DugmeSeridi(IlGrubu grup)
        {
            TableLayoutPanel serit = new TableLayoutPanel();
            serit.Dock = DockStyle.Bottom;
            serit.Height = 36;
            serit.ColumnCount = 2;
            serit.RowCount = 1;
            serit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            serit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            serit.Controls.Add(YardimciDugme("Tümü", grup, true));
            serit.Controls.Add(YardimciDugme("Temizle", grup, false));

            return serit;
        }

        private Button YardimciDugme(string metin, IlGrubu grup, bool sec)
        {
            Button dugme = new Button();
            dugme.Text = metin;
            dugme.Font = new Font("Segoe UI", 8.25F);
            dugme.Dock = DockStyle.Fill;
            dugme.Margin = new Padding(1);

            dugme.Click += delegate
            {
                CheckedListBox liste = ilKutulari[grup];

                liste.BeginUpdate();
                for (int i = 0; i < liste.Items.Count; i++) liste.SetItemChecked(i, sec);
                liste.EndUpdate();
            };

            return dugme;
        }

        private void Kota_Degisti(object sender, EventArgs e)
        {
            NumericUpDown kutu = sender as NumericUpDown;
            if (kutu == null) return;

            IlGrubu grup = kutu.Tag as IlGrubu;
            if (grup == null) return;

            grup.Kota = (int)kutu.Value;

            CLog.Detail("KOTA DEGISTI", grup.Ad + " -> " + grup.Kota);
        }

        /// <summary>
        /// ItemCheck kutunun ESKI halinde tetikleniyor; yeni deger
        /// e.NewValue'da geliyor, listeden okumak yanlis sonuc verir.
        /// </summary>
        private void IlKutusu_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            CheckedListBox liste = sender as CheckedListBox;
            if (liste == null) return;

            IlSatiri satir = liste.Items[e.Index] as IlSatiri;
            if (satir == null) return;

            satir.Yayin = (e.NewValue == CheckState.Checked);
        }

        private bool secimTemizleniyor;

        /// <summary>
        /// Ayni anda yalnizca BIR grupta secili il olur. Yoksa eski bir secim
        /// baska grupta kalir ve "seçilenden devam" ilk buldugu grubu alirdi.
        /// </summary>
        private void IlKutusu_SecimDegisti(object sender, EventArgs e)
        {
            if (secimTemizleniyor) return;

            CheckedListBox secilen = sender as CheckedListBox;
            if (secilen == null || secilen.SelectedIndex < 0) { SecimiGoster(); return; }

            secimTemizleniyor = true;

            try
            {
                foreach (CheckedListBox diger in ilKutulari.Values)
                    if (diger != secilen) diger.ClearSelected();
            }
            finally
            {
                secimTemizleniyor = false;
                SecimiGoster();
            }
        }

        /// <summary> Listede secili satir ve grubu. Hicbiri secili degilse false. </summary>
        private bool SeciliIl(out IlGrubu grup, out IlSatiri il)
        {
            foreach (KeyValuePair<IlGrubu, CheckedListBox> giris in ilKutulari)
            {
                IlSatiri satir = giris.Value.SelectedItem as IlSatiri;

                if (satir != null)
                {
                    grup = giris.Key;
                    il   = satir;
                    return true;
                }
            }

            grup = null;
            il   = null;

            MessageBox.Show("Önce listeden bir il seçin.");
            return false;
        }

        /// <summary> Donus secilen ilden devam eder. </summary>
        private void SecilendenDevam_Click(object sender, EventArgs e)
        {
            IlGrubu grup;
            IlSatiri il;

            if (!SeciliIl(out grup, out il)) return;

            motor.IldenDevam(grup, il);
            DurumuTazele();
        }

        /// <summary>
        /// Secilen ile gidip ORADA KALIR: alt ve ust seritler sayfa
        /// degistirmeye devam eder ama il ilerlemez.
        /// </summary>
        private void SecileneGit_Click(object sender, EventArgs e)
        {
            IlGrubu grup;
            IlSatiri il;

            if (!SeciliIl(out grup, out il)) return;

            motor.IlSabitle(grup, il);
            DurumuTazele();
        }

        /// <summary> Sabitlemeyi kaldirir, il yeniden donmeye baslar. </summary>
        private void Devam_Click(object sender, EventArgs e)
        {
            motor.IlSabitlemeyiKaldir();
            DurumuTazele();
        }

        #endregion

        #region Otomatik baglanti ve nabiz

        /// <summary>
        /// Nabiz zamanlayicisi ARKA PLANDA calisiyor.
        ///
        /// Yoklama komutu cevap beklediginden UI thread'inde olsaydi
        /// baglanti koptugunda arayuz zaman asimi boyunca donardi.
        /// </summary>
        private System.Threading.Timer nabizZamanlayici;
        private volatile bool nabizCalisiyor;

        /// <summary> Iki tik ust uste binmesin diye. </summary>
        private int nabizMesgul;

        private void NabziKur()
        {
            nabizCalisiyor = true;

            int ms = Math.Max(3, CEkranSecenekleri.NabizAralik) * 1000;

            nabizZamanlayici = new System.Threading.Timer(
                NabizTik, null, ms, ms);

            CLog.Log("NABIZ KURULDU", CEkranSecenekleri.NabizAralik + " sn");
        }

        /// <summary>
        /// Her tik iki is yapiyor:
        ///
        ///   AC acik ve bagli degilsek  -> baglanmayi dener.
        ///   HB acik ve bagliysak       -> hatti yoklar.
        ///
        /// Yoklama neden gerekli: TCP baglantisi karsi taraf sessizce
        /// olduğunde "bagli" gorunmeye devam edebiliyor. Soket acik ama
        /// motor cevap vermiyorsa uygulama komut gonderdigini sanip
        /// ekrani dondurur. Kucuk bir GET bunu ortaya cikariyor.
        /// </summary>
        private void NabizTik(object durum)
        {
            if (!nabizCalisiyor) return;

            // Onceki tik hala surerse bu tik atlaniyor.
            if (System.Threading.Interlocked.Exchange(ref nabizMesgul, 1) == 1) return;

            try
            {
                if (!engine.isConnected)
                {
                    if (CEkranSecenekleri.OtomatikBaglan) OtomatikBaglan();
                    return;
                }

                if (!CEkranSecenekleri.Nabiz) return;

                // Yan etkisi olmayan, birkac baytlik bir sorgu.
                if (engine.SendAndWait("VERSION GET", 4000) != null) return;

                CLog.Error("NABIZ ALINAMADI", "engine cevap vermiyor, baglanti kapatiliyor");

                engine.Disconnect();
                if (CEkranSecenekleri.OtomatikBaglan) OtomatikBaglan();
            }
            catch (Exception ex)
            {
                CLog.Error("NABIZ HATASI", ex.Message);
            }
            finally
            {
                System.Threading.Interlocked.Exchange(ref nabizMesgul, 0);
            }
        }

        /// <summary>
        /// Listedeki secili engine'e baglanmayi dener.
        ///
        /// Secili engine bir alanda tutuluyor, arka plan thread'inden
        /// ComboBox okunmuyor: SafeInvoke asenkron oldugu icin degeri
        /// oradan almak hicbir zaman zamaninda donmezdi.
        ///
        /// Baglanmanin kendisi bloklamiyor; VizClient BeginConnect
        /// kullaniyor ve 3 saniyede bir kendi de yeniden deniyor.
        /// </summary>
        private void OtomatikBaglan()
        {
            EngineInfo secili = seciliEngine;
            if (secili == null) return;

            CLog.Log("OTOMATIK BAGLANTI", secili.IP + ":" + secili.Port);
            engine.Connect(secili);
        }

        /// <summary> Arka plandaki nabiz thread'inin okudugu secili engine. </summary>
        private volatile EngineInfo seciliEngine;

        #endregion

        #region Veri kaynagi

        /// <summary>
        /// Acilista veri nereden gelecek.
        ///
        /// API modunda bile once ONBELLEK dosyasi okunuyor. C ekrani 24 saat
        /// calisiyor ve gece yarisi yeniden baslatilabiliyor; API o an kapaliysa
        /// bos ekranla acilmak kabul edilemez. Gercek veri birkac saniye sonra
        /// arka planda gelip uzerine yaziyor.
        /// </summary>
        private void VeriyiIlkYukle()
        {
            if (ApiAyarlari.ApiKullan && File.Exists(ConfigPaths.CacheFile))
            {
                if (DataService.DosyadanYukle(ConfigPaths.CacheFile))
                {
                    CLog.Log("VERI ONBELLEKTEN", ConfigPaths.CacheFile);
                    return;
                }

                CLog.Error("ONBELLEK OKUNAMADI", "API'den beklenecek");
            }

            if (!ApiAyarlari.ApiKullan) DataService.Load();
        }

        private void VeriKaynaginiKur()
        {
            VeriKaynagi.OnYeniVeri += VeriKaynagi_OnYeniVeri;
            VeriKaynagi.OnDurum    += VeriKaynagi_OnDurum;

            // Besleme uyarisi varken gostergeye tiklayinca tam liste.
            lbl_veri.Cursor = Cursors.Hand;
            lbl_veri.Click += delegate
            {
                string[] u = VeriKaynagi.BeslemeUyarilari;
                if (u.Length == 0) return;

                MessageBox.Show(string.Join("\n\n", u) +
                    "\n\nBu il / seçimlerde ekrandaki rakamlar eski olabilir.\n" +
                    "Ayrıntı: beslemenin konsolu ya da /durum sayfası.",
                    "BESLEME UYARISI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };

            VeriKaynagi.Baslat();
            VeriGostergesiniTazele();
        }

        /// <summary>
        /// Arka planda yeni veri cozuldu.
        ///
        /// Nesneyi yerine koymak index sozluklerini bastan kuruyor; bu is UI
        /// thread'inde yapilmali, yoksa tam o anda okuyan donus motoru yarim
        /// tabloyla karsilasir.
        ///
        /// EKRANA DOKUNULMUYOR: yeni veri bir sonraki sayfa gecisinde
        /// kendiliginden yansiyor, operator onayi beklenmiyor.
        /// </summary>
        private void VeriKaynagi_OnYeniVeri(SecimVerisi veri, int surum, DateTime guncelleme)
        {
            SafeInvoke(delegate
            {
                bool ilkVeri = !DataService.Yuklendi;

                DataService.Uygula(veri);

                // Onbelleksiz ilk acilista kutular bos veriyle kurulmustu;
                // secim listesi degistiginde de (gece yeni secim tanimlandi)
                // kutular yeniden doldurulmali. Secili secim korunuyor.
                if (ilkVeri || SecimListesiDegisti())
                {
                    CLog.Log("SECIM LISTESI YENILENDI", DataService.Veri.Secimler.Count + " secim");
                    SecimleriYukle();
                }

                // Il listesi veri yokken plaka numarasiyla kurulmustu.
                // Gruplar yeniden OKUNMUYOR: operatorun kapattigi iller ve
                // kotalar korunsun; yalnizca adlar tazeleniyor.
                if (ilkVeri)
                {
                    IlGruplari.AdlariTazele();
                    IlKutulariniKur();
                }

                VeriGostergesiniTazele();
                DurumuTazele();
            });
        }

        /// <summary> Verideki secim kodlari kutulardakinden farkli mi. </summary>
        private bool SecimListesiDegisti()
        {
            HashSet<string> kutuda = new HashSet<string>();

            foreach (object o in cmb_cb.Items) { Secim s = o as Secim; if (s != null) kutuda.Add(s.Kod); }
            foreach (object o in cmb_mv.Items) { Secim s = o as Secim; if (s != null) kutuda.Add(s.Kod); }

            if (kutuda.Count != DataService.Veri.Secimler.Count) return true;

            foreach (Secim s in DataService.Veri.Secimler)
                if (!kutuda.Contains(s.Kod)) return true;

            return false;
        }

        private void VeriKaynagi_OnDurum(KaynakDurumu durum, string aciklama)
        {
            SafeInvoke(VeriGostergesiniTazele);
        }

        private void VeriGostergesiniTazele()
        {
            if (!ApiAyarlari.ApiKullan)
            {
                lbl_veri.Text = "YEREL VERİ";
                lbl_veri.BackColor = Tema.Notr;
                return;
            }

            switch (VeriKaynagi.Durum)
            {
                case KaynakDurumu.Bagli:
                    string[] uyarilar = VeriKaynagi.BeslemeUyarilari;

                    // Besleme sorunu: veri geliyor gibi gorunse de bir il ya
                    // da secim guncellenmiyor. Gosterge turuncu, tiklayinca liste.
                    if (uyarilar.Length > 0)
                    {
                        lbl_veri.Text = "BESLEME UYARISI (" + uyarilar.Length + ")  — tıkla";
                        lbl_veri.BackColor = Color.FromArgb(214, 96, 20);
                        break;
                    }

                    lbl_veri.Text = "VERİ  " + VeriKaynagi.SonGuncelleme.ToString("HH:mm") +
                                    "   (sürüm " + VeriKaynagi.SonSurum + ")";
                    lbl_veri.BackColor = Tema.Yesil;
                    break;

                case KaynakDurumu.Kopuk:
                    lbl_veri.Text = "API YOK";
                    lbl_veri.BackColor = Tema.Kirmizi;
                    break;

                default:
                    lbl_veri.Text = "VERİ BEKLENİYOR";
                    lbl_veri.BackColor = Tema.Notr;
                    break;
            }
        }

        #endregion

        #region Baglanti ve sahne

        private void EngineleriYukle()
        {
            cmb_engine.Items.Clear();

            foreach (EngineInfo en in EngineRepository.Engines)
                cmb_engine.Items.Add(en);

            if (cmb_engine.Items.Count > 0) cmb_engine.SelectedIndex = 0;

            seciliEngine = cmb_engine.SelectedItem as EngineInfo;
            cmb_engine.SelectedIndexChanged += delegate
            {
                seciliEngine = cmb_engine.SelectedItem as EngineInfo;
            };
        }

        private void Baglan_Click(object sender, EventArgs e)
        {
            if (engine.isConnected)
            {
                CLog.Log("OPERATOR", "BAGLANTIYI KES");

                // Bilerek kesilen baglanti kopma degil: geri baglaninca
                // yayin kendiliginden surdurulmemeli.
                operatorKesti = true;
                engine.Disconnect();
                DurumuTazele();
                return;
            }

            EngineInfo secili = cmb_engine.SelectedItem as EngineInfo;

            if (secili == null)
            {
                MessageBox.Show("Önce listeden bir engine seçin.");
                return;
            }

            CLog.Log("OPERATOR", "BAGLAN " + secili.IP + ":" + secili.Port);
            operatorKesti = false;
            engine.Connect(secili);

            DurumuTazele();
        }

        /// <summary>
        /// Baglanti kurulunca yalnizca durum yenilenir.
        ///
        /// Sahne KENDILIGINDEN yuklenmiyor; operator SAHNEYİ VER'e basiyor.
        /// Yayin sirasinda ag kopup baglanti tazelendiginde sahnenin
        /// kendiliginden yeniden yuklenmesi ekrandaki grafigi sifirlardi
        /// ve bunu izleyici gorurdu.
        ///
        /// Ayar dosyasinda YUKLEME = BOSSA / HER secilirse baglanti
        /// aninda da yuklenir; yayin makinesinde ELLE birakilmali.
        /// </summary>
        private void Engine_OnConnected(VizEngine en)
        {
            SafeInvoke(delegate
            {
                DurumuTazele();

                // Kopmadan once yayindaysak once onu surdur; sahne YUKLENMEZ.
                if (kopmadaYayindaydi)
                {
                    YayiniSurdur();
                    return;
                }

                if (SahneAyarlari.Yukleme == YuklemeModu.Elle) return;

                if (SahneAyarlari.Yukleme == YuklemeModu.Bossa && KatmanDolu())
                {
                    CLog.Log("SAHNE YUKLENMEDI", SahneAyarlari.Layer + " dolu, dokunulmadi");
                    return;
                }

                SahneyiYukle();
            });
        }

        /// <summary>
        /// SAHNEYİ VER: sahneyi katmana yukler.
        ///
        /// Yukleme sahneyi TASARIM HALINE dondurur: director id'leri
        /// degisir, yazdigimiz butun degerler silinir. O yuzden ardindan
        /// SAHNEYİ OKU'ya basmak sart; indeks burada gecersiz sayiliyor
        /// ki uygulama olmayan id'lere komut gondermeye devam etmesin.
        /// </summary>
        private void SahneVer_Click(object sender, EventArgs e)
        {
            if (!engine.isConnected)
            {
                MessageBox.Show("Önce engine'e bağlanın.");
                return;
            }

            if (SahneAyarlari.SahneYolu.Length == 0)
            {
                MessageBox.Show("sahne dosyasında SAHNE satırı boş.");
                return;
            }

            // Donus surerken sahneyi yeniden yuklemek ekrandaki grafigi
            // sifirlar; operator bunu bilerek yapiyor olmali.
            if (motor.Yayinda)
            {
                DialogResult cevap = MessageBox.Show(
                    "Şeritler şu anda EKRANDA.\n\n" +
                    "Sahneyi yeniden yüklemek ekrandaki grafiği sıfırlar ve " +
                    "dönüşü durdurur.\n\nDevam edilsin mi?",
                    "SAHNEYİ VER", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (cevap != DialogResult.Yes) return;

                motor.Al();
            }

            SahneyiYukle();
            DurumuTazele();
        }

        private void SahneyiYukle()
        {
            CLog.Log("SAHNE YUKLENIYOR", SahneAyarlari.Layer + " <- " + SahneAyarlari.SahneYolu);
            engine.Send(SahneAyarlari.YuklemeKomutu());

            // Yeni yuklenen sahnede eski director id'leri gecersiz.
            sahne.Indeks.Temizle();
        }

        /// <summary>
        /// Katmanda sahne var mi.
        ///
        /// Bos katmanda "TREE GET" bos cevap donuyor. Cevap alinamazsa
        /// (zaman asimi) katman DOLU sayiliyor: emin olamadigimizda
        /// yayindaki bir grafigi sifirlamaktansa hic dokunmamak iyi.
        /// </summary>
        private bool KatmanDolu()
        {
            string cevap = engine.SendAndWait(SahneAyarlari.AgacKomutu(), 5000);

            if (cevap == null)
            {
                CLog.Error("KATMAN OKUNAMADI", SahneAyarlari.Layer + " - dolu varsayildi");
                return true;
            }

            return cevap.Trim().Length > 0;
        }

        private void Engine_OnDisconnected(VizEngine en)
        {
            SafeInvoke(delegate
            {
                // Engine gidince donusu durdurmak sart: zamanlayicilar
                // calismaya devam eder, her sayfada olmayan bir baglantiya
                // komut gondermeye calisip log'u hata ile doldurur.
                if (motor.Yayinda)
                {
                    // Operator kendisi kesmediyse bu bir kopma: baglanti
                    // geri gelince yayin kendiliginden surdurulecek.
                    kopmadaYayindaydi = !operatorKesti;

                    CLog.Error("YAYIN DURDURULDU", "engine baglantisi koptu" +
                        (kopmadaYayindaydi ? " - baglanti gelince surdurulecek" : ""));
                    motor.Al();
                }

                operatorKesti = false;
                DurumuTazele();
            });
        }

        /// <summary> Kopma aninda donus yayindaydi; baglanti gelince surdurulecek. </summary>
        private bool kopmadaYayindaydi;

        /// <summary> Baglanti operator tarafindan bilerek kesildi. </summary>
        private bool operatorKesti;

        /// <summary> Yayin kendiliginden surdurulemedi; operator SAHNEYİ VER / OKU / VER yapmali. </summary>
        private bool operatorGerekli;

        /// <summary>
        /// Kopmadan sonra baglanti geri geldi: donusu sahneyi YUKLEMEDEN
        /// surdurur.
        ///
        /// Ag kopmasinda engine sahneyi kaybetmez; yalnizca director id'leri
        /// tazelenmek icin sahne yeniden okunuyor (SAHNEYİ OKU ile ayni is)
        /// ve donus VER ile ayni yoldan baslatiliyor.
        ///
        /// Katman BOSSA engine yeniden baslamis demektir. O durumda sahneye
        /// dokunulmuyor - YUKLEME = ELLE karari bozulmasin - ve operator
        /// uyariliyor.
        /// </summary>
        private void YayiniSurdur()
        {
            kopmadaYayindaydi = false;

            try
            {
                if (!KatmanDolu())
                {
                    OperatoruUyar("katman bos, engine yeniden baslamis olabilir");
                    return;
                }

                if (!sahne.SahneyiOku())
                {
                    OperatoruUyar("sahne okunamadi");
                    return;
                }

                if (!DataService.Yuklendi || !IlGruplari.Hazir)
                {
                    OperatoruUyar("veri ya da donus listesi hazir degil");
                    return;
                }

                motor.Ver();

                if (!motor.Yayinda)
                {
                    OperatoruUyar("donus baslatilamadi");
                    return;
                }

                operatorGerekli = false;
                CLog.Log("YAYIN SURDURULDU", "baglanti geri geldi, sahne yeniden okundu");
            }
            catch (Exception ex)
            {
                OperatoruUyar(ex.Message);
            }
            finally
            {
                DurumuTazele();
            }
        }

        private void OperatoruUyar(string sebep)
        {
            operatorGerekli = true;
            CLog.Error("YAYIN SURDURULEMEDI",
                sebep + " - operator gerekli: SAHNEYİ VER / SAHNEYİ OKU / VER");
        }

        /// <summary>
        /// Sahnenin stage'ini okur ve director listesini doldurur.
        ///
        /// Engine yeniden baslarsa ya da sahne yeniden yuklenirse butun id'ler
        /// degisir; o durumda bunun tekrar calismasi sart, yoksa uygulama
        /// sessizce olmayan id'lere komut gondermeye baslar.
        /// </summary>
        private void Oku_Click(object sender, EventArgs e)
        {
            if (!engine.isConnected)
            {
                MessageBox.Show("Önce engine'e bağlanın.");
                return;
            }

            Cursor = Cursors.WaitCursor;

            try
            {
                if (!sahne.SahneyiOku())
                {
                    MessageBox.Show(
                        "Sahne okunamadı.\n\n" +
                        "Katmanda sahne var mı? Önce SAHNEYİ VER'e basmayı deneyin.");
                    return;
                }

                if (CEkranSecenekleri.OtomatikBasla && !motor.Yayinda && DataService.Yuklendi)
                {
                    CLog.Log("YAYIN", "otomatik veriliyor");
                    motor.Ver();
                }
            }
            finally
            {
                Cursor = Cursors.Default;
                DurumuTazele();
            }
        }

        private void Ver_Click(object sender, EventArgs e)
        {
            if (!sahne.Hazir)
            {
                MessageBox.Show("Önce SAHNEYİ OKU.");
                return;
            }

            if (!DataService.Yuklendi)
            {
                MessageBox.Show("Veri yüklenmedi. API çalışıyor mu?");
                return;
            }

            if (!IlGruplari.Hazir)
            {
                MessageBox.Show("Dönüşe girecek il yok.\n\n" +
                                "Bir grubun \"arka arkaya\" sayısını 0'dan büyük yapın " +
                                "ve en az bir ilin kutusunu işaretleyin.");
                return;
            }

            motor.Ver();
            operatorGerekli = false;
            DurumuTazele();
        }

        #endregion

        #region Durum gostergesi

        private void Motor_OnSayfaDegisti(Serit serit, CEkranSayfasi sayfa)
        {
            DurumuTazele();
        }

        private void DurumuTazele()
        {
            bool bagli = engine.isConnected;

            btn_baglan.Text     = bagli ? "BAĞLANTIYI KES" : "BAĞLAN";
            lbl_durum.Text      = bagli ? "VIZ BAĞLI" : "VIZ BAĞLI DEĞİL";
            lbl_durum.BackColor = bagli ? Tema.Yesil : Tema.Kirmizi;
            cmb_engine.Enabled  = !bagli;

            bool yayinda = motor.Yayinda;

            if (yayinda) operatorGerekli = false;

            bool ilAktif = (motor.Alt.Donuyor && !motor.Alt.VeriBekliyor) ||
                           (motor.Ust.Donuyor && !motor.Ust.VeriBekliyor);
            bool bekliyor = yayinda && !ilAktif && (!motor.Sol.Donuyor || motor.Sol.VeriBekliyor);
            lbl_onair.Text = operatorGerekli ? "DURDU — OPERATÖR GEREKLİ"
                : !yayinda ? "EKRANDA DEĞİL"
                : bekliyor ? "VERİ BEKLENİYOR"
                : "EKRANDA    " + (ilAktif ? DonusMotoru.Baglam.IlAdi : "TÜRKİYE");
            lbl_onair.BackColor = bekliyor ? Tema.Sari : (yayinda || operatorGerekli) ? Tema.Kirmizi : Tema.Notr;
            lbl_onair.ForeColor = bekliyor ? Tema.Metin : Color.White;

            // Akis: BAĞLAN -> SAHNEYİ VER -> SAHNEYİ OKU -> HAZIRLA / VER
            btn_sahneVer.Enabled = bagli;
            btn_oku.Enabled      = bagli;
            btn_hazirla.Enabled  = bagli && sahne.Hazir && !yayinda;
            btn_ver.Enabled      = bagli && sahne.Hazir;

            lbl_indeks.Text = sahne.Hazir
                ? (sahne.Indeks.Sayi + " director okundu")
                : "sahne okunmadı — SAHNEYİ OKU'ya basın";

            lbl_altDurum.Text = SeritYazisi(motor.Alt);
            lbl_ustDurum.Text = SeritYazisi(motor.Ust);
            lbl_solDurum.Text = SeritYazisi(motor.Sol);

            btn_ustAtla.Enabled = motor.Ust.Donuyor;
            btn_altAtla.Enabled = motor.Alt.Donuyor;
            btn_solAtla.Enabled = motor.Sol.Donuyor;
            btn_devam.Enabled = motor.IlSabit;
            akisDurumu.Text = motor.IlSabit ? "İL SABİT" : "OTOMATİK DÖNÜŞ";
            akisDurumu.ForeColor = motor.IlSabit ? Tema.Kirmizi : Tema.Baslik;
        }

        /// <summary>
        /// "ALT  ALT partiler       ANKARA  5sn"
        /// SOL hep Turkiye genelini gosteriyor, il yazisi ona yazilmiyor.
        /// </summary>
        private static string SeritYazisi(Serit serit)
        {
            if (!serit.Donuyor)
                return serit.Ad + "    ·    Kapalı";

            // Serit donuyor ama gosterecek verisi yok: ekrandan cekildi.
            if (serit.VeriBekliyor || serit.Sayfa == null)
                return serit.Ad + "    ·    Veri bekleniyor";

            string il = (serit.Ad == "SOL") ? "TÜRKİYE" : DonusMotoru.Baglam.IlAdi;

            return serit.Ad + "    ·    " + il + "\n" + serit.Sayfa.Ad + "    /    " + serit.Sure + " sn";
        }

        #endregion

        #region Log konsolu

        /// <summary>
        /// Log satirlari dogrudan ListBox'a eklenmiyor, kuyruga giriyor.
        /// Tek pakette onlarca komut gonderildiginde her satir icin ayri
        /// ekleme + kaydirma yapmak ekrani gereksiz yere cizdiriyor.
        /// </summary>
        private readonly List<string> logKuyrugu = new List<string>();
        private readonly Timer logZamanlayici = new Timer();

        private void LogKonsolunuKur()
        {
            logZamanlayici.Interval = 250;
            logZamanlayici.Tick += LogKonsolunuTazele;
            logZamanlayici.Start();
        }

        private void CLog_OnLogWritten(string satir)
        {
            lock (logKuyrugu) logKuyrugu.Add(satir);
        }

        private void LogKonsolunuTazele(object sender, EventArgs e)
        {
            string[] yeni;

            lock (logKuyrugu)
            {
                if (logKuyrugu.Count == 0) return;

                yeni = logKuyrugu.ToArray();
                logKuyrugu.Clear();
            }

            lst_log.BeginUpdate();

            if (lst_log.Items.Count + yeni.Length > 500) lst_log.Items.Clear();

            lst_log.Items.AddRange(yeni);
            lst_log.TopIndex = lst_log.Items.Count - 1;

            lst_log.EndUpdate();
        }

        #endregion

        /// <summary>
        /// Soket thread'inden gelen olaylari UI thread'ine tasir.
        /// (Bu olmadan "cross-thread operation" hatasi alinir.)
        /// </summary>
        private void SafeInvoke(Action is_)
        {
            if (IsDisposed || !IsHandleCreated) return;

            if (InvokeRequired) BeginInvoke(is_);
            else is_();
        }
    }
}
