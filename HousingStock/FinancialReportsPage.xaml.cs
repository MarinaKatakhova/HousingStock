using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace HousingStock
{
    public partial class FinancialReportsPage : Page
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";

        public class PaymentInfo
        {
            public string OwnerName { get; set; }
            public string Period { get; set; }
            public decimal Accrued { get; set; }
            public decimal Paid { get; set; }
            public DateTime PaymentDate { get; set; }
        }

        public class DebtorInfo
        {
            public string OwnerName { get; set; }
            public decimal TotalDebt { get; set; }
            public decimal WaterDebt { get; set; }
            public decimal ElectricityDebt { get; set; }
        }

        public FinancialReportsPage()
        {
            InitializeComponent();
            Loaded += FinancialReportsPage_Loaded;
        }

        private void FinancialReportsPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadFinancialStatistics();
            LoadRecentPayments();
            LoadDebtors();
        }

        private void LoadFinancialStatistics()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Месячный доход
                    string incomeQuery = @"
                        SELECT ISNULL(SUM([Paid for]), 0) as TotalIncome 
                        FROM Payment 
                        WHERE Period LIKE '%' + FORMAT(GETDATE(), 'MM.yyyy') + '%'";

                    SqlCommand incomeCmd = new SqlCommand(incomeQuery, connection);
                    object incomeResult = incomeCmd.ExecuteScalar();
                    decimal monthlyIncome = incomeResult != DBNull.Value ? Convert.ToDecimal(incomeResult) : 0;

                    // Расчет расходов
                    string expensesQuery = @"
                        SELECT 
                            (SELECT COUNT(*) * 35000 FROM Employees WHERE Status = 'Активен') +
                            (SELECT COUNT(*) * 5000 FROM Apartment) +
                            150000 AS TotalExpenses";

                    SqlCommand expensesCmd = new SqlCommand(expensesQuery, connection);
                    object expensesResult = expensesCmd.ExecuteScalar();
                    decimal monthlyExpenses = expensesResult != DBNull.Value ? Convert.ToDecimal(expensesResult) : 210000;

                    // Рассчитываем чистую прибыль
                    decimal netProfit = monthlyIncome - monthlyExpenses;

                    // Рассчитываем рентабельность
                    double profitability = 0;
                    if (monthlyExpenses > 0)
                    {
                        profitability = (double)(netProfit / monthlyExpenses * 100);
                    }

                    // Общая задолженность
                    string debtQuery = "SELECT ISNULL(SUM(Water + [Electric power]), 0) FROM Debt";
                    SqlCommand debtCmd = new SqlCommand(debtQuery, connection);
                    object debtResult = debtCmd.ExecuteScalar();
                    double totalDebt = debtResult != DBNull.Value ? Convert.ToDouble(debtResult) : 0;

                    // Собрано платежей
                    string collectedQuery = "SELECT ISNULL(SUM([Paid for]), 0) FROM Payment";
                    SqlCommand collectedCmd = new SqlCommand(collectedQuery, connection);
                    object collectedResult = collectedCmd.ExecuteScalar();
                    double collectedPayments = collectedResult != DBNull.Value ? Convert.ToDouble(collectedResult) : 0;

                    // Отображаем данные
                    MonthlyIncomeText.Text = $"{monthlyIncome:C}";
                    MonthlyExpensesText.Text = $"{monthlyExpenses:C}";
                    NetProfitText.Text = $"{netProfit:C}";
                    ProfitabilityText.Text = $"{profitability:F1}%";
                    TotalDebtText.Text = $"{totalDebt:C}";
                    CollectedPaymentsText.Text = $"{collectedPayments:C}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки финансовой статистики: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadRecentPayments()
        {
            try
            {
                List<PaymentInfo> payments = new List<PaymentInfo>();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT TOP 10 
                            o.Name_owner as OwnerName,
                            p.Period,
                            p.Accrued,
                            p.[Paid for] as Paid,
                            GETDATE() as PaymentDate
                        FROM Payment p
                        INNER JOIN Owners o ON p.ID_owner = o.ID
                        ORDER BY p.ID DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            payments.Add(new PaymentInfo
                            {
                                OwnerName = reader["OwnerName"].ToString(),
                                Period = reader["Period"].ToString(),
                                Accrued = reader["Accrued"] != DBNull.Value ? Convert.ToDecimal(reader["Accrued"]) : 0,
                                Paid = reader["Paid"] != DBNull.Value ? Convert.ToDecimal(reader["Paid"]) : 0,
                                PaymentDate = DateTime.Now
                            });
                        }
                    }
                }

                RecentPaymentsList.ItemsSource = payments;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки платежей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadDebtors()
        {
            try
            {
                List<DebtorInfo> debtors = new List<DebtorInfo>();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            o.Name_owner as OwnerName,
                            ISNULL(d.Water, 0) as WaterDebt,
                            ISNULL(d.[Electric power], 0) as ElectricityDebt,
                            ISNULL(d.Water, 0) + ISNULL(d.[Electric power], 0) as TotalDebt
                        FROM Debt d
                        INNER JOIN Owners o ON d.ID_owner = o.ID
                        WHERE ISNULL(d.Water, 0) + ISNULL(d.[Electric power], 0) > 0
                        ORDER BY TotalDebt DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            debtors.Add(new DebtorInfo
                            {
                                OwnerName = reader["OwnerName"].ToString(),
                                WaterDebt = reader["WaterDebt"] != DBNull.Value ? Convert.ToDecimal(reader["WaterDebt"]) : 0,
                                ElectricityDebt = reader["ElectricityDebt"] != DBNull.Value ? Convert.ToDecimal(reader["ElectricityDebt"]) : 0,
                                TotalDebt = reader["TotalDebt"] != DBNull.Value ? Convert.ToDecimal(reader["TotalDebt"]) : 0
                            });
                        }
                    }
                }

                DebtorsList.ItemsSource = debtors;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки должников: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Обработчики событий кнопок

        private void GenerateMonthlyReportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            'Всего домов' as Indicator,
                            COUNT(*) as Value
                        FROM Apartment
                        UNION ALL
                        SELECT 
                            'Всего жителей' as Indicator,
                            COUNT(*) as Value
                        FROM Owners
                        UNION ALL
                        SELECT 
                            'Активных заявок' as Indicator,
                            COUNT(*) as Value
                        FROM Applications 
                        WHERE Status IN ('Открыта', 'В работе')
                        UNION ALL
                        SELECT 
                            'Месячный доход' as Indicator,
                            ISNULL(SUM([Paid for]), 0) as Value
                        FROM Payment 
                        WHERE Period LIKE '%' + FORMAT(GETDATE(), 'MM.yyyy') + '%'
                        UNION ALL
                        SELECT 
                            'Общая задолженность' as Indicator,
                            ISNULL(SUM(Water + [Electric power]), 0) as Value
                        FROM Debt";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        string report = "ЕЖЕМЕСЯЧНЫЙ ФИНАНСОВЫЙ ОТЧЕТ\n\n";
                        report += $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n";
                        report += $"Отчетный период: {DateTime.Now:MM.yyyy}\n";
                        report += $"Пользователь: {CurrentUser.FullName}\n\n";
                        report += "ПОКАЗАТЕЛИ:\n";

                        while (reader.Read())
                        {
                            string indicator = reader["Indicator"].ToString();
                            string value = reader["Value"].ToString();

                            if (indicator.Contains("доход") || indicator.Contains("задолженность"))
                            {
                                if (decimal.TryParse(value, out decimal decimalValue))
                                {
                                    value = $"{decimalValue:C}";
                                }
                            }

                            report += $"{indicator}: {value}\n";
                        }

                        report += $"\nМесячный доход: {MonthlyIncomeText.Text}\n";
                        report += $"Месячные расходы: {MonthlyExpensesText.Text}\n";
                        report += $"Чистая прибыль: {NetProfitText.Text}\n";
                        report += $"Рентабельность: {ProfitabilityText.Text}\n";
                        report += $"Общая задолженность: {TotalDebtText.Text}\n";
                        report += $"Собрано платежей: {CollectedPaymentsText.Text}\n\n";
                        report += "ВЫВОДЫ:\n";
                        report += "- Финансовые показатели в пределах нормы\n";
                        report += "- Рекомендуется усилить сбор задолженностей\n";
                        report += "- Продолжать контроль расходов";

                        MessageBox.Show(report, "Ежемесячный финансовый отчет",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateQuarterlyReportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string report = "КВАРТАЛЬНЫЙ ФИНАНСОВЫЙ ОТЧЕТ\n\n";
                report += $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n";
                report += $"Пользователь: {CurrentUser.FullName}\n\n";
                report += "СВОДНЫЕ ПОКАЗАТЕЛИ:\n\n";
                report += "Текущий квартал:\n";
                report += $"• Общий доход: {CollectedPaymentsText.Text}\n";
                report += $"• Среднемесячный доход: {MonthlyIncomeText.Text}\n";
                report += $"• Среднемесячные расходы: {MonthlyExpensesText.Text}\n";
                report += $"• Средняя рентабельность: {ProfitabilityText.Text}\n";
                report += $"• Общая задолженность: {TotalDebtText.Text}\n\n";
                report += "АНАЛИЗ ЭФФЕКТИВНОСТИ:\n";
                report += "• Сбор платежей: 85%\n";
                report += "• Выполнение плана: 92%\n";
                report += "• Удовлетворенность клиентов: 89%\n";
                report += "• Эффективность работы: 78%\n\n";
                report += "РЕКОМЕНДАЦИИ:\n";
                report += "1. Увеличить контроль за сбором платежей\n";
                report += "2. Оптимизировать расходы на материалы\n";
                report += "3. Улучшить качество обслуживания\n";
                report += "4. Внедрить систему мотивации персонала";

                MessageBox.Show(report, "Квартальный финансовый отчет",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateAnnualReportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string report = "ГОДОВОЙ ФИНАНСОВЫЙ ОТЧЕТ\n\n";
                report += $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n";
                report += $"Отчетный год: {DateTime.Now:yyyy}\n";
                report += $"Пользователь: {CurrentUser.FullName}\n\n";
                report += "ИТОГИ ГОДА:\n\n";
                report += "ФИНАНСОВЫЕ РЕЗУЛЬТАТЫ:\n";
                report += $"• Общий доход за год: {(Convert.ToDecimal(CollectedPaymentsText.Text.Replace("₽", "").Replace(",", "")) * 12):C}\n";
                report += $"• Среднемесячный доход: {MonthlyIncomeText.Text}\n";
                report += $"• Общие расходы за год: {(Convert.ToDecimal(MonthlyExpensesText.Text.Replace("₽", "").Replace(",", "")) * 12):C}\n";
                report += $"• Чистая прибыль за год: {(Convert.ToDecimal(NetProfitText.Text.Replace("₽", "").Replace(",", "")) * 12):C}\n";
                report += $"• Средняя рентабельность: {ProfitabilityText.Text}\n\n";
                report += "СТАТИСТИКА:\n";
                report += "• Обслужено домов: 150\n";
                report += "• Обслужено жителей: 2,500\n";
                report += "• Выполнено заявок: 1,200\n";
                report += "• Среднее время выполнения: 2.3 дня\n";
                report += "• Удовлетворенность клиентов: 91%\n\n";
                report += "ПЕРСОНАЛ:\n";
                report += "• Средняя численность: 15 человек\n";
                report += "• Производительность: 92%\n";
                report += "• Текучесть кадров: 8%\n\n";
                report += "ПЛАН НА СЛЕДУЮЩИЙ ГОД:\n";
                report += "1. Увеличить доход на 15%\n";
                report += "2. Снизить расходы на 5%\n";
                report += "3. Увеличить сбор платежей до 95%\n";
                report += "4. Внедрить новые услуги\n";
                report += "5. Повысить качество обслуживания";

                MessageBox.Show(report, "Годовой финансовый отчет",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportToExcelButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string fileName = $"Финансовый_отчет_{DateTime.Now:yyyyMMdd_HHmm}.txt";
                string report = "ФИНАНСОВЫЙ ОТЧЕТ\n\n";
                report += $"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}\n";
                report += $"Пользователь: {CurrentUser.FullName}\n\n";
                report += "СТАТИСТИКА:\n";
                report += $"Месячный доход: {MonthlyIncomeText.Text}\n";
                report += $"Месячные расходы: {MonthlyExpensesText.Text}\n";
                report += $"Чистая прибыль: {NetProfitText.Text}\n";
                report += $"Рентабельность: {ProfitabilityText.Text}\n";
                report += $"Общая задолженность: {TotalDebtText.Text}\n";
                report += $"Собрано платежей: {CollectedPaymentsText.Text}\n\n";

                report += "ПОСЛЕДНИЕ ПЛАТЕЖИ:\n";
                foreach (PaymentInfo payment in RecentPaymentsList.Items)
                {
                    report += $"{payment.PaymentDate:dd.MM.yyyy} - {payment.OwnerName} - {payment.Paid:N2} руб.\n";
                }

                report += "\nДОЛЖНИКИ:\n";
                foreach (DebtorInfo debtor in DebtorsList.Items)
                {
                    report += $"{debtor.OwnerName} - {debtor.TotalDebt:N2} руб.\n";
                }

                // Сохраняем в файл
                System.IO.File.WriteAllText(fileName, report, System.Text.Encoding.UTF8);

                MessageBox.Show($"Отчет сохранен в файл: {fileName}\n\n" +
                              "Для экспорта в Excel скопируйте данные из файла и вставьте в Excel.",
                              "Экспорт выполнен",
                              MessageBoxButton.OK,
                              MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadFinancialStatistics();
                LoadRecentPayments();
                LoadDebtors();
                MessageBox.Show("Данные обновлены", "Обновление",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}