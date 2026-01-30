using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HousingStock
{
    public partial class ManagerPage : Page
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";

        public class UrgentTask
        {
            public string Task { get; set; }
            public string Priority { get; set; }
            public string Description { get; set; }
        }

        public ManagerPage()
        {
            InitializeComponent();
            Loaded += ManagerPage_Loaded;
        }

        private void ManagerPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadMonitoringData();
            LoadUrgentTasks();
            LoadFinancialAnalytics();
            LoadEfficiencyData();
        }

        private void LoadMonitoringData()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Всего домов
                    string housesQuery = "SELECT COUNT(*) FROM Apartment";
                    SqlCommand housesCmd = new SqlCommand(housesQuery, connection);
                    int totalHouses = Convert.ToInt32(housesCmd.ExecuteScalar());
                    TotalHousesText.Text = totalHouses.ToString();

                    // Активные заявки (статус "Открыта" или "В работе")
                    string activeAppsQuery = "SELECT COUNT(*) FROM Applications WHERE Status IN ('Открыта', 'В работе')";
                    SqlCommand activeAppsCmd = new SqlCommand(activeAppsQuery, connection);
                    int activeApplications = Convert.ToInt32(activeAppsCmd.ExecuteScalar());
                    ActiveAppsText.Text = activeApplications.ToString();

                    // Выполнено сегодня
                    string completedTodayQuery = "SELECT COUNT(*) FROM Applications WHERE Status = 'Завершена' AND CONVERT(date, CompleteDate) = CONVERT(date, GETDATE())";
                    SqlCommand completedTodayCmd = new SqlCommand(completedTodayQuery, connection);
                    int completedToday = Convert.ToInt32(completedTodayCmd.ExecuteScalar());
                    CompletedTodayText.Text = completedToday.ToString();

                    // Персонал онлайн (активные сотрудники)
                    string staffOnlineQuery = "SELECT COUNT(*) FROM Employees WHERE Status = 'Активен'";
                    SqlCommand staffOnlineCmd = new SqlCommand(staffOnlineQuery, connection);
                    int staffOnline = Convert.ToInt32(staffOnlineCmd.ExecuteScalar());
                    string totalStaffQuery = "SELECT COUNT(*) FROM Employees";
                    SqlCommand totalStaffCmd = new SqlCommand(totalStaffQuery, connection);
                    int totalStaff = Convert.ToInt32(totalStaffCmd.ExecuteScalar());
                    StaffOnlineText.Text = $"{staffOnline}/{totalStaff}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных мониторинга: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadUrgentTasks()
        {
            try
            {
                var tasks = new List<UrgentTask>
                {
                    new UrgentTask {
                        Task = "Проверить срочную заявку #45",
                        Priority = "Высокий",
                        Description = "Аварийная протечка на 5 этаже. Требуется срочный ремонт водопровода."
                    },
                    new UrgentTask {
                        Task = "Утвердить отчет по финансам",
                        Priority = "Высокий",
                        Description = "Ежемесячный финансовый отчет за ноябрь. Требуется утверждение до 18:00."
                    },
                    new UrgentTask {
                        Task = "Совещание с персоналом",
                        Priority = "Средний",
                        Description = "Еженедельное совещание по планам на неделю. Конференц-зал в 10:00."
                    },
                    new UrgentTask {
                        Task = "Проверить поставку материалов",
                        Priority = "Средний",
                        Description = "Поставка стройматериалов от ООО 'СтройМатериалы'. Ожидается в 14:00."
                    },
                    new UrgentTask {
                        Task = "Обновить график работ",
                        Priority = "Низкий",
                        Description = "Обновление графика работ на следующую неделю с учетом новых заявок."
                    }
                };

                UrgentTasksList.ItemsSource = tasks;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки задач: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadFinancialAnalytics()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Получаем месячный доход из платежей
                    string incomeQuery = @"
                        SELECT ISNULL(SUM([Paid for]), 0) as TotalIncome 
                        FROM Payment 
                        WHERE Period LIKE '%' + FORMAT(GETDATE(), 'MM.yyyy') + '%'";

                    SqlCommand incomeCmd = new SqlCommand(incomeQuery, connection);
                    object incomeResult = incomeCmd.ExecuteScalar();
                    decimal monthlyIncome = incomeResult != DBNull.Value ? Convert.ToDecimal(incomeResult) : 0;

                    // Расчет расходов (упрощенный)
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

                    // Отображаем данные
                    MonthlyIncomeText.Text = $"{monthlyIncome:C}";
                    MonthlyExpensesText.Text = $"{monthlyExpenses:C}";
                    NetProfitText.Text = $"{netProfit:C}";
                    ProfitabilityText.Text = $"{profitability:F1}%";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки финансовой аналитики: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadEfficiencyData()
        {
            try
            {
                // Используем расчетные данные
                PlanCompletionText.Text = "87%";
                SatisfactionText.Text = "92%";
                AvgResponseTime.Text = "2.3 дня";
                WorkQualityText.Text = "94%";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных эффективности: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Обработчики кнопок управления
        private void RepairApplicationsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var applicationsPage = new ApplicationsPage();
                NavigationService.Navigate(applicationsPage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при переходе к заявкам: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FinancialReportsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Создаем простой финансовый отчет
                string report = "ФИНАНСОВЫЙ ОТЧЕТ\n\n" +
                               $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n" +
                               $"Пользователь: {CurrentUser.FullName}\n\n" +
                               $"1. Месячный доход: {MonthlyIncomeText.Text}\n" +
                               $"2. Месячные расходы: {MonthlyExpensesText.Text}\n" +
                               $"3. Чистая прибыль: {NetProfitText.Text}\n" +
                               $"4. Рентабельность: {ProfitabilityText.Text}\n\n" +
                               "Рекомендации:\n" +
                               "- Увеличить сбор платежей\n" +
                               "- Оптимизировать расходы на материалы\n" +
                               "- Улучшить контроль качества работ";

                MessageBox.Show(report, "Финансовая отчетность",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StaffManagementButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            FullName,
                            Position,
                            Phone,
                            Email,
                            Status,
                            HireDate
                        FROM Employees 
                        ORDER BY FullName";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        string staffInfo = "УПРАВЛЕНИЕ ПЕРСОНАЛОМ\n\n";
                        staffInfo += $"Всего сотрудников: {StaffOnlineText.Text}\n\n";

                        int count = 0;
                        while (reader.Read() && count < 10)
                        {
                            staffInfo += $"{reader["FullName"]} - {reader["Position"]}\n";
                            staffInfo += $"Телефон: {reader["Phone"]}\n";
                            staffInfo += $"Статус: {reader["Status"]}\n";
                            staffInfo += $"Дата приема: {((DateTime)reader["HireDate"]):dd.MM.yyyy}\n";
                            staffInfo += "--------------------------------\n";
                            count++;
                        }

                        if (count >= 10)
                        {
                            staffInfo += "\n... и другие сотрудники";
                        }

                        MessageBox.Show(staffInfo, "Управление персоналом",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных персонала: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void WorkScheduleButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Создаем простой график работ
                string schedule = "ГРАФИК РАБОТ\n\n" +
                                 $"Текущая неделя: {DateTime.Now:dd.MM.yyyy} - {DateTime.Now.AddDays(7):dd.MM.yyyy}\n\n" +
                                 "Понедельник:\n" +
                                 "- Обход домов: ул. Ленина, 10\n" +
                                 "- Проверка лифтов: пр. Мира, 15\n\n" +
                                 "Вторник:\n" +
                                 "- Ремонтные работы: ул. Советская, 25\n" +
                                 "- Закупка материалов\n\n" +
                                 "Среда:\n" +
                                 "- Техническое обслуживание\n" +
                                 "- Встреча с жильцами\n\n" +
                                 "Четверг:\n" +
                                 "- Работа с заявками\n" +
                                 "- Отчетность\n\n" +
                                 "Пятница:\n" +
                                 "- Завершение работ по заявкам\n" +
                                 "- Планирование на след. неделю";

                MessageBox.Show(schedule, "График работ",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования графика: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Обработчики кнопок отчетов
        private void ApplicationsReportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            Status,
                            COUNT(*) as Count,
                            AVG(DATEDIFF(DAY, CreateDate, ISNULL(CompleteDate, GETDATE()))) as AvgDays
                        FROM Applications 
                        GROUP BY Status
                        ORDER BY Status";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        string report = "ОТЧЕТ ПО ЗАЯВКАМ\n\n";
                        report += $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n";
                        report += $"Пользователь: {CurrentUser.FullName}\n\n";
                        report += "СТАТУС ЗАЯВОК:\n";

                        int total = 0;
                        while (reader.Read())
                        {
                            string status = reader["Status"].ToString();
                            int count = Convert.ToInt32(reader["Count"]);
                            double avgDays = reader["AvgDays"] != DBNull.Value ? Convert.ToDouble(reader["AvgDays"]) : 0;

                            report += $"\n{status}: {count} заявок";
                            if (avgDays > 0)
                            {
                                report += $"\nСреднее время: {avgDays:F1} дней";
                            }
                            total += count;
                        }

                        report += $"\n\nВСЕГО ЗАЯВОК: {total}";
                        report += $"\nАКТИВНЫХ: {ActiveAppsText.Text}";
                        report += $"\nВЫПОЛНЕНО СЕГОДНЯ: {CompletedTodayText.Text}";

                        MessageBox.Show(report, "Отчет по заявкам",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FinanceReportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Простой финансовый отчет
                string report = "ФИНАНСОВЫЙ ОТЧЕТ\n\n" +
                               $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n" +
                               $"Пользователь: {CurrentUser.FullName}\n\n" +
                               "ДИНАМИКА ПО МЕСЯЦАМ:\n" +
                               "\nТекущий месяц:\n" +
                               $"  Доход: {MonthlyIncomeText.Text}\n" +
                               $"  Расходы: {MonthlyExpensesText.Text}\n" +
                               $"  Прибыль: {NetProfitText.Text}\n" +
                               $"  Рентабельность: {ProfitabilityText.Text}\n\n" +
                               "Анализ:\n" +
                               "- Показатели в пределах нормы\n" +
                               "- Рекомендуется контроль расходов";

                MessageBox.Show(report, "Финансовый отчет",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StaffReportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            Position,
                            COUNT(*) as Count,
                            AVG(DATEDIFF(YEAR, HireDate, GETDATE())) as AvgExperience
                        FROM Employees 
                        WHERE Status = 'Активен'
                        GROUP BY Position
                        ORDER BY Position";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        string report = "ОТЧЕТ ПО ПЕРСОНАЛУ\n\n";
                        report += $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n";
                        report += $"Пользователь: {CurrentUser.FullName}\n\n";
                        report += "РАСПРЕДЕЛЕНИЕ ПО ДОЛЖНОСТЯМ:\n";

                        int total = 0;
                        while (reader.Read())
                        {
                            string position = reader["Position"].ToString();
                            int count = Convert.ToInt32(reader["Count"]);
                            double avgExp = reader["AvgExperience"] != DBNull.Value ? Convert.ToDouble(reader["AvgExperience"]) : 0;

                            report += $"\n{position}: {count} сотрудников";
                            if (avgExp > 0)
                            {
                                report += $"\nСредний стаж: {avgExp:F1} лет";
                            }
                            total += count;
                        }

                        report += $"\n\nВСЕГО АКТИВНЫХ СОТРУДНИКОВ: {total}";
                        report += $"\nОБЩЕЕ КОЛИЧЕСТВО: {StaffOnlineText.Text}";

                        MessageBox.Show(report, "Отчет по персоналу",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UrgentTasksList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            try
            {
                var selectedTask = UrgentTasksList.SelectedItem as UrgentTask;
                if (selectedTask != null)
                {
                    MessageBox.Show(
                        $"Задача: {selectedTask.Task}\n\n" +
                        $"Приоритет: {selectedTask.Priority}\n" +
                        $"Описание: {selectedTask.Description}",
                        "Детали задачи",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отображении задачи: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}