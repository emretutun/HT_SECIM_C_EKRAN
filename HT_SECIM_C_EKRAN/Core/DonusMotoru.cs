using HT_SECIM_C_EKRAN.Sayfalar;
using System;
using System.Collections.Generic;

namespace HT_SECIM_C_EKRAN.Core
{
    /// <summary>
    /// C ekraninin donus motoru: uc serit ve ortak il imleci.
    ///
    /// Seritler birbirinden bagimsiz doner ama AYNI ili gosterir - altta
    /// Ankara ustte Izmir olmaz. Il imleci ALT listesi basa dondugunde
    /// ilerliyor: her il icin once adaylar, sonra partiler gorunuyor,
    /// sonra sonraki il.
    ///
    /// SOL bu imlece bakmiyor, her zaman Turkiye genelini gosteriyor.
    ///
    /// Baglam static: sayfalar donus sirasinda ona bakiyor ve tek bir
    /// motor var. Iki motor calistirilacak olursa burasi ornege cevrilmeli.
    /// </summary>
    public class DonusMotoru
    {
        /// <summary> Sayfalarin okudugu ortak baglam. </summary>
        public static readonly CEkranBaglam Baglam = new CEkranBaglam();

        private readonly SahneSurucu surucu;
        private readonly Serit alt;
        private readonly Serit ust;
        private readonly Serit sol;

        /// <summary> Bir seritte sayfa degistiginde tetiklenir; arayuz gostergesi icin. </summary>
        public event Action<Serit, CEkranSayfasi> OnSayfaDegisti;

        public DonusMotoru(SahneSurucu surucu)
        {
            this.surucu = surucu;

            alt = new Serit("ALT", CEkranYollari.ALT, surucu);
            ust = new Serit("ÜST", CEkranYollari.UST, surucu);
            sol = new Serit("SOL", CEkranYollari.SOL, surucu);

            // ALT ve UST ayni ili gosterir; il, IKISI DE turunu bitirince
            // ilerler (SOL hep Turkiye geneli, karismaz). Asagida TurBitti.
            alt.OnTurTamamlandi += TurBitti;
            ust.OnTurTamamlandi += TurBitti;

            foreach (Serit s in Seritler)
                s.OnSayfaDegisti += delegate(Serit serit, CEkranSayfasi sayfa)
                {
                    if (OnSayfaDegisti != null) OnSayfaDegisti(serit, sayfa);
                };
        }

        public Serit Alt { get { return alt; } }
        public Serit Ust { get { return ust; } }
        public Serit Sol { get { return sol; } }

        public Serit[] Seritler { get { return new Serit[] { alt, ust, sol }; } }

        /// <summary> Seritlerden en az biri ekranda mi. </summary>
        public bool Yayinda { get { return alt.Donuyor || ust.Donuyor || sol.Donuyor; } }

        #region Sayfa listeleri

        /// <summary>
        /// Sayfa listelerini SECENEKLERE gore yeniden kurar.
        ///
        /// Operator arayuzde bir secenegi degistirdiginde bu yeniden
        /// cagriliyor; listeler kucuk oldugu icin her seferinde bastan
        /// kurmak, hangi sayfanin hangi kosulda listeye girdigini
        /// takip etmeye calismaktan cok daha az hataya aciktir.
        ///
        /// Sahne agacindan olculen duzenler:
        ///   ALT    : sayfa1 4 satir (adaylar), sayfa2 6 satir (partiler)
        ///   UST_3  : 4 sayfa x 6 satir - sayfa 1-2 oran, sayfa 3-4 oran + vekil
        ///   UST_4  : 2 sayfa x 5 satir - oran + vekil
        ///   UST_5  : 2 sayfa x 2 ittifak     UST_6 : 2 sayfa x 3 ittifak
        ///   SOL_1  : 2 sayfa x 2 aday        SOL_2 : 2 sayfa x 3 aday
        /// </summary>
        public void SayfalariKur()
        {
            // Seritlerin yeniden baslatilmasi gerekip gerekmedigi asagida
            // belli olacak; listeler bosalmadan once bakiliyor.
            bool yayindaydi = Yayinda;

            alt.Sayfalar.Clear();
            ust.Sayfalar.Clear();
            sol.Sayfalar.Clear();

            if (CEkranSecenekleri.AltAktif)
            {
                alt.Sayfalar.Add(new AltAdaylarSayfasi());
                alt.Sayfalar.Add(new AltPartilerSayfasi());
            }

            if (CEkranSecenekleri.UstAktif) UstSayfalari();
            if (CEkranSecenekleri.SolAktif) SolSayfalari();

            CLog.Detail("SAYFA LISTELERI",
                "ALT " + alt.Sayfalar.Count + " / ÜST " + ust.Sayfalar.Count +
                " / SOL " + sol.Sayfalar.Count);

            SeritleriEsitle(yayindaydi);
        }

        /// <summary>
        /// Serit listelerini yayin durumuyla esitler.
        ///
        /// Operator yayin sirasinda bir seridin AKTİF kutusunu kapatinca o
        /// seridin sayfa listesi bosaliyor. Yalnizca zamanlayiciyi durdurmak
        /// yetmez: serit ekranda son sayfasiyla DONMUS halde kalir. Kok
        /// container'in da kapatilmasi gerekiyor - Durdur() bunu yapiyor.
        ///
        /// Tersi de gecerli: yayin surerken kutu tekrar isaretlenirse serit
        /// ekrana geri geliyor, operatorun VER'e basmasi gerekmiyor.
        /// </summary>
        private void SeritleriEsitle(bool yayindaydi)
        {
            foreach (Serit s in Seritler)
            {
                if (s.Sayfalar.Count == 0)
                {
                    if (s.Donuyor)
                    {
                        CLog.Log("SERIT KAPATILDI", s.Ad + " - AKTİF kutusu kapalı");
                        s.Durdur();
                    }

                    continue;
                }

                if (yayindaydi && !s.Donuyor)
                {
                    CLog.Log("SERIT ACILDI", s.Ad + " - AKTİF kutusu işaretlendi");
                    s.Baslat();
                }
            }
        }

        private void UstSayfalari()
        {
            bool ikinci = CEkranSecenekleri.UstIkinciSayfa;

            if (CEkranSecenekleri.UstMod == UstGosterim.OyOrani)
            {
                // UST_3 sayfa 1-2: alti satir, yalnizca oran.
                ust.Sayfalar.Add(new UstPartilerSayfasi(3, 1, 6, 0, false));
                if (ikinci) ust.Sayfalar.Add(new UstPartilerSayfasi(3, 2, 6, 6, false));
            }
            else
            {
                // UST_4: bes satir, oran ve vekil birlikte.
                ust.Sayfalar.Add(new UstPartilerSayfasi(4, 1, 5, 0, true));
                if (ikinci) ust.Sayfalar.Add(new UstPartilerSayfasi(4, 2, 5, 5, true));
            }

            // Vekil sayfalari yukaridaki moddan bagimsiz: ikisi birlikte
            // secilirse once oran, sonra vekil tablosu donuyor.
            if (CEkranSecenekleri.UstMvSayisi)
            {
                ust.Sayfalar.Add(new UstPartilerSayfasi(3, 3, 6, 0, true));
                if (ikinci) ust.Sayfalar.Add(new UstPartilerSayfasi(3, 4, 6, 6, true));
            }

            if (!CEkranSecenekleri.IttifakAktif) return;

            switch (CEkranSecenekleri.Ittifak)
            {
                case IttifakModu.Ilk2:
                    ust.Sayfalar.Add(new UstIttifakSayfasi(5, 1, 2, 0));
                    break;

                case IttifakModu.IkiArtiIki:
                    ust.Sayfalar.Add(new UstIttifakSayfasi(5, 1, 2, 0));
                    ust.Sayfalar.Add(new UstIttifakSayfasi(5, 2, 2, 2));
                    break;

                case IttifakModu.Ilk3:
                    ust.Sayfalar.Add(new UstIttifakSayfasi(6, 1, 3, 0));
                    break;

                default:
                    // 2+3: once iki ittifaklik duzen, sonra uc ittifaklik.
                    ust.Sayfalar.Add(new UstIttifakSayfasi(5, 1, 2, 0));
                    ust.Sayfalar.Add(new UstIttifakSayfasi(6, 1, 3, 0));
                    break;
            }
        }

        private void SolSayfalari()
        {
            switch (CEkranSecenekleri.Sol)
            {
                case SolModu.Ilk2Aday:
                    // SOL_1 sayfa 2 lider ikiliyi gosteriyor.
                    sol.Sayfalar.Add(new SolAdaylarSayfasi(1, 2, 2, 0));
                    break;

                case SolModu.Ilk3Aday:
                    sol.Sayfalar.Add(new SolAdaylarSayfasi(2, 1, 3, 0));
                    break;

                default:
                    // Sahne once ucuncu-dorduncu adayi, sonra lider ikiliyi
                    // gosterecek sekilde tasarlanmis.
                    sol.Sayfalar.Add(new SolAdaylarSayfasi(1, 1, 2, 2));
                    sol.Sayfalar.Add(new SolAdaylarSayfasi(1, 2, 2, 0));
                    break;
            }
        }

        #endregion

        #region VER / AL / HAZIRLA

        /// <summary>
        /// HAZIRLA: seritleri ekrana sokmadan kutulari doldurur.
        /// VER'e basildiginda animasyon bos kutularla baslamasin diye.
        /// </summary>
        public void Hazirla()
        {
            if (!Hazirlanabilir()) return;

            SayfalariKur();
            AyarlariUygula();
            IlGruplari.Basa();
            IlBasa();

            // AKTİF kutusu kapali seritler atlaniyor; bos liste icin
            // "hazirlanamadi" hatasi yazmanin anlami yok.
            foreach (Serit s in Seritler)
                if (s.Sayfalar.Count > 0) s.Hazirla();
        }

        /// <summary> VER: seritleri ekrana verir ve donusu baslatir. </summary>
        public void Ver()
        {
            if (!Hazirlanabilir()) return;

            SayfalariKur();
            AyarlariUygula();

            // Hazirla'dan sonra VER'e basilmis olabilir; o durumda imlecler
            // zaten yerinde, ama Basa() cagirmak da zarar vermez: sadece
            // donus il listesinin basindan baslar.
            if (!Yayinda)
            {
                IlGruplari.Basa();
                IlBasa();
            }

            // AKTİF kutusu kapali serit ekrana verilmiyor.
            foreach (Serit s in Seritler)
                if (s.Sayfalar.Count > 0) s.Baslat();

            CLog.Log("YAYINA VERILDI", Verilenler());
        }

        /// <summary> Ekrana verilen seritlerin adlari; log icin. </summary>
        private string Verilenler()
        {
            string sonuc = "";

            foreach (Serit s in Seritler)
                if (s.Donuyor) sonuc += (sonuc.Length > 0 ? "/" : "") + s.Ad;

            return sonuc.Length > 0 ? sonuc : "hiçbir şerit aktif değil";
        }

        /// <summary> AL: seritleri ekrandan cikarir ve donusu durdurur. </summary>
        public void Al()
        {
            foreach (Serit s in Seritler) s.Durdur();

            CLog.Log("YAYINDAN ALINDI", "ALT/ÜST/SOL");
        }

        private bool Hazirlanabilir()
        {
            if (!surucu.Hazir)
            {
                CLog.Error("SAHNE HAZIR DEGIL", "once sahne okunmali");
                return false;
            }

            if (!Data.DataService.Yuklendi)
            {
                CLog.Error("VERI YOK", "API'den veri gelmedi");
                return false;
            }

            return true;
        }

        /// <summary> Secim kodlarini baglama tasir. </summary>
        public void AyarlariUygula()
        {
            Baglam.SecimCB = CEkranSecenekleri.SecimCB;
            Baglam.SecimMV = CEkranSecenekleri.SecimMV;
        }

        #endregion

        #region Il donusu

        /// <summary>
        /// Il sabitlendi mi. Sabitken alt ve ust seritler sayfa
        /// degistirmeye devam eder ama il ilerlemez.
        /// </summary>
        public bool IlSabit { private set; get; }

        /// <summary>
        /// "SEÇİLENDEN DEVAM ET": donus listedeki secilen ilden devam eder.
        /// Varsa sabitleme de kalkar.
        /// </summary>
        public void IldenDevam(IlGrubu grup, IlSatiri il)
        {
            if (!IlGruplari.Konumlan(grup, il)) return;

            IlSabit = false;

            if (il.Yayin && grup.Kota > 0)
            {
                IlIlerlet();
            }
            else
            {
                // Secilen il donuste degil: isaretsiz ya da grubunun kotasi 0
                // (donus o grubu atlar). Operator onu ACIKCA sectigi icin
                // yine de gosterilir; donus sonra siradaki ilden surer.
                Baglam.Plaka = il.Plaka;
                grup.Imlec++;
            }

            CLog.Log("İLDEN DEVAM", Baglam.IlAdi);

            IleBastanGir();
        }

        /// <summary>
        /// "SEÇİLENE GİT - DUR": secilen ile gidilir ve orada kalinir.
        /// Sayfalar donmeye devam eder, yalnizca il degismez.
        /// </summary>
        public void IlSabitle(IlGrubu grup, IlSatiri il)
        {
            if (il == null) return;

            IlGruplari.Konumlan(grup, il);

            Baglam.Plaka = il.Plaka;
            IlSabit = true;

            CLog.Log("İL SABİTLENDİ", Baglam.IlAdi);

            IleBastanGir();
        }

        /// <summary> "DEVAM ET": sabitleme kalkar, il yeniden donmeye baslar. </summary>
        public void IlSabitlemeyiKaldir()
        {
            if (!IlSabit) return;

            IlSabit = false;
            CLog.Log("İL DÖNÜŞÜ", "devam ediyor");
        }

        private bool altTurBitti;
        private bool ustTurBitti;

        /// <summary> Elle il degistirilirken tur olaylari il ilerletmesin. </summary>
        private bool elleGecis;

        /// <summary>
        /// Operator ili elle degistirdi: iki serit de yeni ile ILK sayfadan
        /// girer ve onceki ilin tur bilgisi silinir. Yoksa secilen il, eski
        /// ilden kalan "tur bitti" isareti yuzunden butun sayfalari
        /// gosterilmeden gecilebilirdi.
        /// </summary>
        private void IleBastanGir()
        {
            elleGecis = true;

            try
            {
                alt.Bastan();
                ust.Bastan();
            }
            finally
            {
                elleGecis = false;
            }

            altTurBitti = false;
            ustTurBitti = false;
        }

        /// <summary>
        /// ALT ya da UST sayfa listesinin sonuna geldi.
        ///
        /// Iki seridin tur sureleri farkli (sayfa sayisi ve sureleri ayri).
        /// Il yalnizca ALT'a bagliyken ALT yeni ile gecince UST birkac saniye
        /// eski ili gostermeye devam ediyor, sonra yeni ilin siralamasina
        /// ORTASINDAN giriyordu.
        ///
        /// Simdi il, donen iki serit de turunu bitirince ilerliyor. Erken
        /// biten serit ayni ilde sayfalarini bastan gosterir; il degistigi
        /// anda digeri de ilk sayfasina alinir. Boylece iki serit yeni ile
        /// birlikte ve ilk sayfadan girer.
        ///
        /// Donmeyen (kapali) serit beklenmez. Veri bekleyen serit her
        /// denemesinde tur bitirmis sayilir, digerini tutmaz.
        /// </summary>
        private void TurBitti(Serit biten)
        {
            // Operatorun sectigi ile giriliyor; sayfa ararken basa donmek
            // ili ilerletmemeli.
            if (elleGecis) return;

            if (biten == alt) altTurBitti = true;
            else              ustTurBitti = true;

            if (alt.Donuyor && !altTurBitti) return;
            if (ust.Donuyor && !ustTurBitti) return;

            altTurBitti = false;
            ustTurBitti = false;

            int onceki = Baglam.Plaka;

            IlIlerlet();

            // Il degismediyse (sabitlenmis, listede tek il) digerine dokunma:
            // kendi turunu surdursun.
            if (Baglam.Plaka == onceki) return;

            // Biten serit zaten ilk sayfasini vermek uzere; digeri de basa alinir.
            Serit diger = (biten == alt) ? ust : alt;
            if (diger.Donuyor) diger.Bastan();
        }

        private void IlBasa()
        {
            IlSabit = false;
            altTurBitti = false;
            ustTurBitti = false;

            int plaka = IlGruplari.Sonraki();
            Baglam.Plaka = plaka < 0 ? 0 : plaka;
        }

        private void IlIlerlet()
        {
            // Operator bir ile sabitlediyse donus ilerlemez.
            if (IlSabit) return;

            int plaka = IlGruplari.Sonraki();

            // Gosterilecek il kalmadiysa ekranda ne varsa o kalsin;
            // il listesini bosaltmak yayini karartmaktan iyidir.
            if (plaka < 0) return;

            Baglam.Plaka = plaka;

            CLog.Detail("IL DEGISTI", Baglam.IlAdi);
        }

        #endregion
    }
}
