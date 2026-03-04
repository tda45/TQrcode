using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Collections.Generic;
using System.IO;
using System.ComponentModel;
using QRCoder;

namespace TQrcodeApp;

public partial class Form1 : Form
{
    // Kategori ve İçerik Yapısı
    private Dictionary<string, string[]> webCategories = new() {
        {"🌐 Web Siteleri", new[] {"Google", "YouTube", "GitHub", "E-Ticaret Sitesi", "Kişisel Blog"}},
        {"📱 Sosyal Medya", new[] {"Instagram", "X (Twitter)", "LinkedIn", "TikTok", "WhatsApp Link"}},
        {"🛠️ Web Araçları", new[] {"Wi-Fi Bağlantı", "E-Mail Gönder", "Konum (Harita)", "SMS Taslağı"}}
    };

    // UI Bileşenleri
    private TreeView treeFeatures = null!;
    private PropertyGrid propGrid = null!;
    private PictureBox picPreview = null!;
    private QRSettings currentSettings = new();

    public Form1()
    {
        // Form Temel Ayarları
        this.Text = "TQrcode - Gelişmiş QR Kod Oluşturucu";
        this.Size = new Size(1150, 850);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(32, 32, 32);

        // 1. İkon ve Başlangıç Logosu Yükleme
        try 
    {
        // Uygulamanın çalıştığı klasördeki logo.ico'yu bul
        string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.ico");
        
        if (File.Exists(iconPath))
        {
            // Bu satır pencerenin sol üstünü ve görev çubuğunu değiştirir
            this.Icon = new Icon(iconPath);
            
            // QR Kodun ortasına gelecek logoyu hazırla
            using (Icon icon = new Icon(iconPath)) 
            {
                currentSettings.Logo = icon.ToBitmap();
            }
        }
    } 
    catch (Exception ex) 
    {
        // Eğer bir hata olursa konsola yazdır (uygulama çökmesin)
        Console.WriteLine("İkon yüklenemedi: " + ex.Message);
    }

        SetupModernUI();
    }

    private void SetupModernUI()
    {
        // --- Sol Menü (TreeView) ---
        treeFeatures = new TreeView { 
            Dock = DockStyle.Left, Width = 280, 
            BackColor = Color.FromArgb(45, 45, 45), ForeColor = Color.White, 
            BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 11)
        };
        
        foreach (var cat in webCategories) {
            var parent = treeFeatures.Nodes.Add(cat.Key);
            foreach (var item in cat.Value) parent.Nodes.Add(item);
        }
        treeFeatures.ExpandAll();
        treeFeatures.AfterSelect += TreeFeatures_AfterSelect;

        // --- Sağ Ana Panel ---
        Panel pnlMain = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
        
        picPreview = new PictureBox { 
            Dock = DockStyle.Top, Height = 400, 
            BorderStyle = BorderStyle.FixedSingle, SizeMode = PictureBoxSizeMode.Zoom, 
            BackColor = Color.White 
        };
        
        propGrid = new PropertyGrid { 
            Dock = DockStyle.Fill, SelectedObject = currentSettings, 
            BackColor = Color.FromArgb(45, 45, 45), ViewForeColor = Color.White, 
            ViewBackColor = Color.FromArgb(45, 45, 45), HelpVisible = false
        };
        // Ayar değiştiğinde anında QR güncelle (Logo aç/kapat için kritik)
        propGrid.PropertyValueChanged += (s, e) => GenerateUltraQR();

        // --- Butonlar Paneli ---
        FlowLayoutPanel pnlButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 100, Padding = new Padding(0, 10, 0, 0) };
        
        Button btnGenerate = CreateButton("⚡ OLUŞTUR", Color.DarkCyan, 250);
        btnGenerate.Click += (s, e) => GenerateUltraQR();

        Button btnSave = CreateButton("💾 PNG İNDİR", Color.ForestGreen, 250);
        btnSave.Click += (s, e) => SaveAsPng();

        Button btnCopy = CreateButton("📋 KOPYALA", Color.SlateGray, 250);
        btnCopy.Click += (s, e) => {
            if (picPreview.Image != null) {
                Clipboard.SetImage(picPreview.Image);
                MessageBox.Show("QR Kod panoya kopyalandı!", "TQrcode");
            }
        };

        pnlButtons.Controls.AddRange(new Control[] { btnGenerate, btnSave, btnCopy });
        pnlMain.Controls.Add(propGrid);
        pnlMain.Controls.Add(pnlButtons);
        pnlMain.Controls.Add(picPreview);
        this.Controls.Add(pnlMain);
        this.Controls.Add(treeFeatures);
    }

    private Button CreateButton(string text, Color backColor, int width)
    {
        return new Button {
            Text = text, Width = width, Height = 75,
            FlatStyle = FlatStyle.Flat, BackColor = backColor,
            ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
    }

    private void TreeFeatures_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node == null || e.Node.Parent == null) return;
        currentSettings.Icerik = e.Node.Text switch {
            "Google" => "https://www.google.com",
            "YouTube" => "https://www.youtube.com",
            "GitHub" => "https://github.com/",
            "Instagram" => "https://instagram.com/",
            "WhatsApp Link" => "https://wa.me/905000000000",
            "Wi-Fi Bağlantı" => "WIFI:S:AgAdi;T:WPA;P:Sifre;;",
            _ => "https://tqrcode.com"
        };
        propGrid.Refresh();
        GenerateUltraQR();
    }

    private void GenerateUltraQR()
    {
        try {
            using QRCodeGenerator qrGenerator = new();
            QRCodeData qrCodeData = qrGenerator.CreateQrCode(currentSettings.Icerik, (QRCodeGenerator.ECCLevel)(int)currentSettings.HataDuzeltme);
            using QRCode qrCode = new(qrCodeData);

            // LOGO SEÇENEĞİ KONTROLÜ
            Bitmap? logoToUse = currentSettings.LogoKullan ? currentSettings.Logo : null;

            picPreview.Image = qrCode.GetGraphic(
                currentSettings.Cozunurluk, 
                currentSettings.QR_Rengi, 
                currentSettings.ArkaPlan_Rengi, 
                logoToUse, 
                currentSettings.LogoBoyutu
            );
        } catch { /* Hata yönetimi */ }
    }

    private void SaveAsPng()
    {
        if (picPreview.Image == null) return;
        using SaveFileDialog sfd = new() { Filter = "PNG Image|*.png", FileName = "TQrcode_Result" };
        if (sfd.ShowDialog() == DialogResult.OK) {
            picPreview.Image.Save(sfd.FileName, ImageFormat.Png);
            MessageBox.Show("Başarıyla kaydedildi!", "TQrcode");
        }
    }
}

// --- Ayarlar Sınıfı ---
public class QRSettings
{
    [Category("1. Web İçeriği"), Description("QR kodun içeriği.")]
    public string Icerik { get; set; } = "https://tqrcode.com";

    [Category("1. Web İçeriği"), Description("QR kalitesi.")]
    public int Cozunurluk { get; set; } = 20;

    [Category("2. Görünüm")] public Color QR_Rengi { get; set; } = Color.Black;
    [Category("2. Görünüm")] public Color ArkaPlan_Rengi { get; set; } = Color.White;

    [Category("3. Marka (Logo)"), Description("Logoyu açar veya kapatır.")]
    public bool LogoKullan { get; set; } = true;

    [Category("3. Marka (Logo)")] public Bitmap? Logo { get; set; }
    [Category("3. Marka (Logo)")] public int LogoBoyutu { get; set; } = 15;

    [Category("4. Teknik")] public ECC_Seviyesi HataDuzeltme { get; set; } = ECC_Seviyesi.Yuksek_H;
    public enum ECC_Seviyesi { Dusuk_L = 0, Orta_M = 1, Iyi_Q = 2, Yuksek_H = 3 }
}