namespace HT_SECIM_C_EKRAN
{
    partial class IlGrubuPaneli
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.kutu = new System.Windows.Forms.GroupBox();
            this.liste = new System.Windows.Forms.CheckedListBox();
            this.pnl_kota = new System.Windows.Forms.Panel();
            this.lbl_kota = new System.Windows.Forms.Label();
            this.kota = new System.Windows.Forms.NumericUpDown();
            this.dugmeler = new System.Windows.Forms.TableLayoutPanel();
            this.btn_tumu = new System.Windows.Forms.Button();
            this.btn_temizle = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.kota)).BeginInit();
            this.kutu.SuspendLayout();
            this.pnl_kota.SuspendLayout();
            this.dugmeler.SuspendLayout();
            this.SuspendLayout();
            //
            // kutu
            //
            this.kutu.BackColor = System.Drawing.Color.White;
            this.kutu.Dock = System.Windows.Forms.DockStyle.Fill;
            this.kutu.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.kutu.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(90)))), ((int)(((byte)(134)))));
            this.kutu.Location = new System.Drawing.Point(0, 0);
            this.kutu.Name = "kutu";
            this.kutu.Padding = new System.Windows.Forms.Padding(6, 4, 6, 6);
            this.kutu.Size = new System.Drawing.Size(196, 674);
            this.kutu.Text = "İLLER";
            this.kutu.Controls.Add(this.liste);
            this.kutu.Controls.Add(this.dugmeler);
            this.kutu.Controls.Add(this.pnl_kota);
            //
            // liste
            //
            this.liste.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.liste.Dock = System.Windows.Forms.DockStyle.Fill;
            this.liste.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.liste.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(24)))), ((int)(((byte)(42)))), ((int)(((byte)(64)))));
            this.liste.IntegralHeight = false;
            this.liste.Location = new System.Drawing.Point(6, 48);
            this.liste.Name = "liste";
            this.liste.Size = new System.Drawing.Size(184, 584);
            //
            // pnl_kota
            //
            this.pnl_kota.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnl_kota.Location = new System.Drawing.Point(6, 20);
            this.pnl_kota.Name = "pnl_kota";
            this.pnl_kota.Size = new System.Drawing.Size(184, 28);
            this.pnl_kota.Controls.Add(this.lbl_kota);
            this.pnl_kota.Controls.Add(this.kota);
            //
            // lbl_kota
            //
            this.lbl_kota.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lbl_kota.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(24)))), ((int)(((byte)(42)))), ((int)(((byte)(64)))));
            this.lbl_kota.Location = new System.Drawing.Point(2, 6);
            this.lbl_kota.Name = "lbl_kota";
            this.lbl_kota.Size = new System.Drawing.Size(64, 16);
            this.lbl_kota.Text = "Peş peşe";
            //
            // kota
            //
            this.kota.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.kota.Location = new System.Drawing.Point(66, 2);
            this.kota.Maximum = new decimal(new int[] { 81, 0, 0, 0 });
            this.kota.Name = "kota";
            this.kota.Size = new System.Drawing.Size(54, 23);
            //
            // dugmeler
            //
            this.dugmeler.ColumnCount = 2;
            this.dugmeler.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.dugmeler.Location = new System.Drawing.Point(6, 632);
            this.dugmeler.Name = "dugmeler";
            this.dugmeler.RowCount = 1;
            this.dugmeler.Size = new System.Drawing.Size(184, 36);
            this.dugmeler.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.dugmeler.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.dugmeler.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.dugmeler.Controls.Add(this.btn_tumu, 0, 0);
            this.dugmeler.Controls.Add(this.btn_temizle, 1, 0);
            //
            // btn_tumu
            //
            this.btn_tumu.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btn_tumu.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_tumu.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(24)))), ((int)(((byte)(42)))), ((int)(((byte)(64)))));
            this.btn_tumu.Location = new System.Drawing.Point(1, 1);
            this.btn_tumu.Margin = new System.Windows.Forms.Padding(1);
            this.btn_tumu.Name = "btn_tumu";
            this.btn_tumu.Size = new System.Drawing.Size(90, 34);
            this.btn_tumu.Text = "Tümü";
            //
            // btn_temizle
            //
            this.btn_temizle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btn_temizle.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_temizle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(24)))), ((int)(((byte)(42)))), ((int)(((byte)(64)))));
            this.btn_temizle.Location = new System.Drawing.Point(93, 1);
            this.btn_temizle.Margin = new System.Windows.Forms.Padding(1);
            this.btn_temizle.Name = "btn_temizle";
            this.btn_temizle.Size = new System.Drawing.Size(90, 34);
            this.btn_temizle.Text = "Temizle";
            //
            // IlGrubuPaneli
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.Name = "IlGrubuPaneli";
            this.Size = new System.Drawing.Size(196, 674);
            this.Controls.Add(this.kutu);
            ((System.ComponentModel.ISupportInitialize)(this.kota)).EndInit();
            this.dugmeler.ResumeLayout(false);
            this.pnl_kota.ResumeLayout(false);
            this.kutu.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.GroupBox kutu;
        private System.Windows.Forms.CheckedListBox liste;
        private System.Windows.Forms.Panel pnl_kota;
        private System.Windows.Forms.Label lbl_kota;
        private System.Windows.Forms.NumericUpDown kota;
        private System.Windows.Forms.TableLayoutPanel dugmeler;
        private System.Windows.Forms.Button btn_tumu;
        private System.Windows.Forms.Button btn_temizle;
    }
}
