using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CargoDiagnostic.Models;
using CargoDiagnostic.Services.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CargoDiagnostic.Services.Implementations
{
    public class PdfReportService : IReportService
    {
        public PdfReportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        private static IContainer SectionHeader(IContainer container)
        {
            return container
                .Background(Colors.Orange.Darken2)
                .Padding(5)
                .DefaultTextStyle(x => x.SemiBold().Color(Colors.White).FontSize(12));
        }

        private static IContainer GroupHeader(IContainer container)
        {
            return container
                .Background(Colors.Orange.Lighten4)
                .BorderBottom(1).BorderColor(Colors.Orange.Medium)
                .Padding(5);
        }

        private static IContainer TableHeader(IContainer container)
        {
            return container
                .BorderBottom(1).BorderColor(Colors.Black)
                .Background(Colors.Grey.Lighten4)
                .PaddingVertical(2)
                .PaddingHorizontal(5)
                .DefaultTextStyle(x => x.SemiBold().FontSize(9));
        }

        private static IContainer TableCell(IContainer container)
        {
            return container
                .BorderBottom(1).BorderColor(Colors.Grey.Lighten3)
                .PaddingVertical(2)
                .PaddingHorizontal(5)
                .DefaultTextStyle(x => x.FontSize(9));
        }

        private static IContainer TableFooter(IContainer container)
        {
            return container
                .BorderTop(1).BorderColor(Colors.Black)
                .Background(Colors.Grey.Lighten3)
                .PaddingVertical(4)
                .PaddingHorizontal(5)
                .DefaultTextStyle(x => x.SemiBold().FontSize(10));
        }

        public Task GenerateOrdersReportAsync(IEnumerable<Order> orders, string filePath)
        {
            return Task.Run(() =>
            {
                var sortedOrders = orders.OrderByDescending(o => o.DateOfCreation).ToList();
                var total = sortedOrders.Count;
                var active = sortedOrders.Count(o => o.StatusId != 3 && o.StatusId != 4);
                var completed = sortedOrders.Count(o => o.StatusId == 3);

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4.Landscape());
                        page.Margin(1.5f, Unit.Centimetre);
                        page.PageColor(Colors.White);
                        page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Arial"));

                        page.Header().PaddingBottom(10).Row(row =>
                        {
                            row.RelativeItem().Text("Отчёт по заявкам").SemiBold().FontSize(18).FontColor(Colors.Orange.Medium);
                            row.RelativeItem().AlignRight().Text($"Сформировано: {DateTime.Now:g}").FontSize(10).FontColor(Colors.Grey.Darken1);
                        });

                        page.Content().Column(col =>
                        {
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(c =>
                                {
                                    c.ConstantColumn(30);
                                    c.ConstantColumn(60);
                                    c.RelativeColumn(1.5f);
                                    c.RelativeColumn(1.2f);
                                    c.RelativeColumn(1.2f);
                                    c.ConstantColumn(90);
                                });

                                table.Header(h =>
                                {
                                    h.Cell().Element(TableHeader).Text("№");
                                    h.Cell().Element(TableHeader).Text("Дата");
                                    h.Cell().Element(TableHeader).Text("Автомобиль");
                                    h.Cell().Element(TableHeader).Text("Клиент");
                                    h.Cell().Element(TableHeader).Text("Мастер");
                                    h.Cell().Element(TableHeader).Text("Статус");
                                });

                                foreach (var order in sortedOrders)
                                {
                                    table.Cell().Element(TableCell).Text(order.Id.ToString());
                                    table.Cell().Element(TableCell).Text(order.DateOfCreation.ToShortDateString());

                                    table.Cell().Element(TableCell).Column(c =>
                                    {
                                        c.Item().Text($"{order.Car.Brand} {order.Car.Model}").SemiBold();
                                        c.Item().Text(order.Car.NumPlate).FontSize(8).FontColor(Colors.Grey.Darken2);
                                    });

                                    table.Cell().Element(TableCell).Text(order.Client.FullName);
                                    table.Cell().Element(TableCell).Text(order.Worker?.FullName ?? "-");

                                    var color = order.StatusId == 3 ? Colors.Green.Darken1 : Colors.Orange.Darken2;
                                    table.Cell().Element(TableCell).Text(order.StatusTitle).FontColor(color).SemiBold();
                                }
                            });

                            col.Item().PaddingTop(15).Background(Colors.Grey.Lighten4).Padding(10).Row(row =>
                            {
                                row.RelativeItem().Text("СВОДКА:").SemiBold();
                                row.RelativeItem().Text($"Всего: {total}");
                                row.RelativeItem().Text($"Активных: {active}");
                                row.RelativeItem().Text($"Завершенных: {completed}");
                            });
                        });

                        page.Footer().AlignCenter().Text(x => { x.CurrentPageNumber(); x.Span(" / "); x.TotalPages(); });
                    });
                }).GeneratePdf(filePath);
            });
        }

        public Task GenerateMasterReportAsync(IEnumerable<MasterPerformanceStats> stats, string filePath, DateTime start, DateTime end)
        {
            return Task.Run(() =>
            {
                var sortedStats = stats.OrderByDescending(s => s.Efficiency).ThenByDescending(s => s.CompletedOrders).ToList();
                var bestWorker = sortedStats.FirstOrDefault();

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(1.5f, Unit.Centimetre);
                        page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                        page.Header().PaddingBottom(10).Column(c =>
                        {
                            c.Item().Text("Отчет по персоналу").SemiBold().FontSize(18).FontColor(Colors.Orange.Medium);
                            c.Item().Text($"Период: {start:d} - {end:d}").FontSize(10);
                        });

                        page.Content().Column(col =>
                        {
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(c =>
                                {
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(1);
                                    c.RelativeColumn(1);
                                    c.RelativeColumn(1);
                                    c.RelativeColumn(1.2f);
                                });

                                table.Header(h =>
                                {
                                    h.Cell().Element(TableHeader).Text("Сотрудник");
                                    h.Cell().Element(TableHeader).Text("Должность");
                                    h.Cell().Element(TableHeader).Text("Всего");
                                    h.Cell().Element(TableHeader).Text("Готово");
                                    h.Cell().Element(TableHeader).Text("КПД");
                                    h.Cell().Element(TableHeader).Text("Посл. заказ");
                                });

                                foreach (var item in sortedStats)
                                {
                                    table.Cell().Element(TableCell).Text(item.MasterName).SemiBold();
                                    table.Cell().Element(TableCell).Text(item.Position);
                                    table.Cell().Element(TableCell).Text(item.TotalOrders.ToString());
                                    table.Cell().Element(TableCell).Text(item.CompletedOrders.ToString());
                                    table.Cell().Element(TableCell).Text($"{item.Efficiency:F0}%");
                                    table.Cell().Element(TableCell).Text(item.LastOrderDate?.ToShortDateString() ?? "-");
                                }
                            });

                            // ВЫВОД ЛУЧШЕГО РАБОТНИКА
                            if (bestWorker != null && bestWorker.TotalOrders > 0)
                            {
                                col.Item().PaddingTop(20).Background(Colors.Green.Lighten5).Border(1).BorderColor(Colors.Green.Medium).Padding(10).Row(r =>
                                {
                                    r.RelativeItem().Column(c =>
                                    {
                                        c.Item().Text("ЛУЧШИЙ СОТРУДНИК").FontSize(14).SemiBold().FontColor(Colors.Green.Darken2);
                                        c.Item().Text($"{bestWorker.MasterName} ({bestWorker.Position})").FontSize(12);
                                        c.Item().Text($"Выполнено заявок: {bestWorker.CompletedOrders} (КПД {bestWorker.Efficiency:F0}%)").FontSize(10).Italic();
                                    });
                                    // ИСПРАВЛЕНО: Вместо иконки кубка (которая была квадратом) используем текст "#1"
                                    r.ConstantItem(60).AlignMiddle().AlignCenter().Text("#1").FontSize(30).ExtraBold().FontColor(Colors.Green.Darken2);
                                });
                            }
                        });

                        page.Footer().AlignCenter().Text(x => { x.CurrentPageNumber(); x.Span(" / "); x.TotalPages(); });
                    });
                }).GeneratePdf(filePath);
            });
        }

        public Task GenerateBrandReportAsync(IEnumerable<BrandStats> stats, string filePath, DateTime start, DateTime end)
        {
            return Task.Run(() =>
            {
                var carBrands = stats.Where(s => s.Category == "Автомобиль").OrderByDescending(s => s.Count).ToList();
                var trailerBrands = stats.Where(s => s.Category == "Прицеп").OrderByDescending(s => s.Count).ToList();

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(1.5f, Unit.Centimetre);
                        page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                        page.Header().PaddingBottom(15).Column(c =>
                        {
                            c.Item().Text("Сводный отчет по производителям").SemiBold().FontSize(18).FontColor(Colors.Orange.Medium);
                            c.Item().Text($"Период: {start:d} - {end:d}").FontSize(10);
                        });

                        page.Content().Column(col =>
                        {
                            void DrawCategorySection(string title, List<BrandStats> brands)
                            {
                                if (brands.Count == 0) return;

                                col.Item().PaddingBottom(10).Text(title).FontSize(16).SemiBold().FontColor(Colors.Black).Underline();

                                foreach (var brand in brands)
                                {
                                    col.Item().PaddingBottom(10).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(0).Column(c =>
                                    {
                                        c.Item().Background(Colors.Grey.Lighten4).Padding(5).Row(row =>
                                        {
                                            row.RelativeItem().Text(brand.BrandName).FontSize(12).SemiBold();
                                            row.RelativeItem().AlignRight().Text($"Всего: {brand.Count} ({brand.Percentage:F1}%)");
                                        });

                                        if (brand.Models != null && brand.Models.Any())
                                        {
                                            c.Item().Padding(5).Table(table =>
                                            {
                                                table.ColumnsDefinition(cols =>
                                                {
                                                    cols.RelativeColumn();
                                                    cols.ConstantColumn(80);
                                                });

                                                foreach (var model in brand.Models)
                                                {
                                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten4).Padding(2).Text(model.Name);
                                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten4).Padding(2).AlignRight().Text(model.Count.ToString());
                                                }
                                            });
                                        }
                                        else
                                        {
                                            c.Item().Padding(5).Text("Нет детализации по моделям").Italic().FontColor(Colors.Grey.Medium);
                                        }
                                    });
                                }

                                col.Item().Height(20);
                            }

                            DrawCategorySection("АВТОМОБИЛИ", carBrands);
                            DrawCategorySection("ПРИЦЕПЫ", trailerBrands);
                        });

                        page.Footer().AlignCenter().Text(x => { x.CurrentPageNumber(); x.Span(" / "); x.TotalPages(); });
                    });
                }).GeneratePdf(filePath);
            });
        }
    }
}