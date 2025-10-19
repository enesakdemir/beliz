using iTextSharp.text;
using iTextSharp.text.pdf;
using DersProgramiMVC.Models;
using System.IO;
using System.Collections.Generic;

namespace DersProgramiMVC.Services
{
    public class PdfService
    {
        public byte[] GenerateDersProgramiPdf(List<DersProgrami> dersProgrami, string ogretmenAdi, string bolum)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                Document document = new Document(PageSize.A4, 25, 25, 30, 30);
                PdfWriter writer = PdfWriter.GetInstance(document, ms);

                document.Open();

                // Başlık
                Font titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16);
                Paragraph title = new Paragraph($"{ogretmenAdi} - Ders Programı", titleFont);
                title.Alignment = Element.ALIGN_CENTER;
                document.Add(title);

                // Alt başlık (Bölüm)
                Font subtitleFont = FontFactory.GetFont(FontFactory.HELVETICA, 12);
                Paragraph subtitle = new Paragraph($"{bolum} bölümü öğretmeni", subtitleFont);
                subtitle.Alignment = Element.ALIGN_CENTER;
                subtitle.SpacingAfter = 20f;
                document.Add(subtitle);

                // Tablo
                PdfPTable table = new PdfPTable(6); // 1 saat sütunu + 5 gün
                table.WidthPercentage = 100;
                table.DefaultCell.Padding = 5;
                table.DefaultCell.HorizontalAlignment = Element.ALIGN_CENTER;
                table.DefaultCell.VerticalAlignment = Element.ALIGN_MIDDLE;

                // Başlık hücreleri
                Font headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
                string[] headers = { "Saat", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
                foreach (string header in headers)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(header, headerFont));
                    cell.HorizontalAlignment = Element.ALIGN_CENTER;
                    cell.VerticalAlignment = Element.ALIGN_MIDDLE;
                    cell.BackgroundColor = new BaseColor(240, 240, 240); // Light gray color
                    cell.Padding = 5;
                    table.AddCell(cell);
                }

                // Saatler
                string[] saatler = { "08:30", "09:30", "10:30", "11:30", "12:30", "13:30", "14:30" };
                Font contentFont = FontFactory.GetFont(FontFactory.HELVETICA, 9);

                foreach (string saat in saatler)
                {
                    // Saat hücresi
                    table.AddCell(new Phrase(saat, contentFont));

                    // Her gün için
                    foreach (string gun in headers.Skip(1)) // İlk eleman "Saat" olduğu için atlıyoruz
                    {
                        var ders = dersProgrami.FirstOrDefault(d => 
                            d.Gun == gun && 
                            d.BaslangicSaati.ToString(@"hh\:mm") == saat);

                        if (ders != null)
                        {
                            var cellContent = new Paragraph();
                            cellContent.Add(new Phrase($"{ders.Ders?.DersAdi}\n", contentFont));
                            cellContent.Add(new Phrase($"{ders.Sinif?.SinifAdi}", FontFactory.GetFont(FontFactory.HELVETICA, 8)));
                            
                            PdfPCell cell = new PdfPCell(cellContent);
                            cell.HorizontalAlignment = Element.ALIGN_CENTER;
                            cell.VerticalAlignment = Element.ALIGN_MIDDLE;
                            table.AddCell(cell);
                        }
                        else
                        {
                            table.AddCell(new Phrase("-", contentFont));
                        }
                    }
                }

                document.Add(table);

                // Alt bilgi
                Paragraph footer = new Paragraph($"Oluşturulma Tarihi: {DateTime.Now:dd.MM.yyyy HH:mm}", 
                    FontFactory.GetFont(FontFactory.HELVETICA, 8));
                footer.Alignment = Element.ALIGN_RIGHT;
                footer.SpacingBefore = 10f;
                document.Add(footer);

                document.Close();
                return ms.ToArray();
            }
        }
    }
} 