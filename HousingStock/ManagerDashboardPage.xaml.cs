using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace HousingStock
{
    public partial class ManagerDashboardPage : Page
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";

        public ManagerDashboardPage()
        {
            InitializeComponent();
            Loaded += ManagerDashboardPage_Loaded;
        }

        private void ManagerDashboardPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadFinancialData();
            LoadStaffData();
            LoadTasksData();
            CalculateEfficiency();
        }

        private void LoadFinancialData()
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

                    // Чистая прибыль
                    decimal netProfit = monthlyIncome - monthlyExpenses;

                    // Рентабельность
                    double profitability = 0;
                    if (monthlyExpenses > 0)
                    {
                        profitability = (double)(netProfit / monthlyExpenses * 100);
                    }

                    MonthlyIncomeText.Text = $"{monthlyIncome:N0} руб.";
                    MonthlyExpensesText.Text = $"{monthlyExpenses:N0} руб.";
                    NetProfitText.Text = $"{netProfit:N0} руб.";
                    ProfitabilityText.Text = $"{profitability:F1}%";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки финансовых данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadStaffData()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Всего сотрудников
                    string totalQuery = "SELECT COUNT(*) FROM Employees";
                    SqlCommand totalCmd = new SqlCommand(totalQuery, connection);
                    int totalStaff = Convert.ToInt32(totalCmd.ExecuteScalar());

                    // Активных сотрудников
                    string activeQuery = "SELECT COUNT(*) FROM Employees WHERE Status = 'Активен'";
                    SqlCommand activeCmd = new SqlCommand(activeQuery, connection);
                    int activeStaff = Convert.ToInt32(activeCmd.ExecuteScalar());

                    // Средний стаж
                    string experienceQuery = "SELECT AVG(DATEDIFF(YEAR, HireDate, GETDATE())) FROM Employees WHERE Status = 'Активен'";
                    SqlCommand experienceCmd = new SqlCommand(experienceQuery, connection);
                    object expResult = experienceCmd.ExecuteScalar();
                    double avgExperience = expResult != DBNull.Value ? Convert.ToDouble(expResult) : 0;

                    TotalStaffText.Text = totalStaff.ToString();
                    ActiveStaffText.Text = activeStaff.ToString();
                    AvgExperienceText.Text = $"{avgExperience:F1} лет";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных персонала: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTasksData()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Всего заявок
                    string totalQuery = "SELECT COUNT(*) FROM Applications";
                    SqlCommand totalCmd = new SqlCommand(totalQuery, connection);
                    int totalTasks = Convert.ToInt32(totalCmd.ExecuteScalar());

                    // Заявок в работе
                    string inProgressQuery = "SELECT COUNT(*) FROM Applications WHERE Status IN ('В работе', 'Открыта')";
                    SqlCommand inProgressCmd = new SqlCommand(inProgressQuery, connection);
                    int inProgressTasks = Convert.ToInt32(inProgressCmd.ExecuteScalar());

                    // Завершенных заявок
                    string completedQuery = "SELECT COUNT(*) FROM Applications WHERE Status = 'Завершена'";
                    SqlCommand completedCmd = new SqlCommand(completedQuery, connection);
                    int completedTasks = Convert.ToInt32(completedCmd.ExecuteScalar());

                    TotalTasksText.Text = totalTasks.ToString();
                    InProgressTasksText.Text = inProgressTasks.ToString();
                    CompletedTasksText.Text = completedTasks.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных задач: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateEfficiency()
        {
            try
            {
                decimal resourceProfit = 1200000; 
                decimal resourceCosts = 850000;  
                double resourceProfitability = 0;

                if (resourceCosts > 0)
                {
                    resourceProfitability = (double)(resourceProfit / resourceCosts * 100);
                }

                ResourceProfitText.Text = $"{resourceProfit:N0} руб.";
                ResourceCostsText.Text = $"{resourceCosts:N0} руб.";
                ResourceProfitabilityText.Text = $"{resourceProfitability:F1}%";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка расчета эффективности: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ManageStaffButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция управления персоналом в разработке", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void PlanWorkButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция планирования работ в разработке", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void AnalyticalReportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string report = "АНАЛИТИЧЕСКИЙ ОТЧЕТ\n\n" +
                               $"Дата: {DateTime.Now:dd.MM.yyyy}\n" +
                               $"Пользователь: {CurrentUser.FullName}\n\n" +
                               "ФИНАНСОВЫЕ ПОКАЗАТЕЛИ:\n" +
                               $"• Месячный доход: {MonthlyIncomeText.Text}\n" +
                               $"• Месячные расходы: {MonthlyExpensesText.Text}\n" +
                               $"• Чистая прибыль: {NetProfitText.Text}\n" +
                               $"• Рентабельность: {ProfitabilityText.Text}\n\n" +
                               "ЭФФЕКТИВНОСТЬ КОМПАНИИ:\n" +
                               $"• Прибыль от ресурсов: {ResourceProfitText.Text}\n" +
                               $"• Затраты на ресурсы: {ResourceCostsText.Text}\n" +
                               $"• Рентабельность ресурсов: {ResourceProfitabilityText.Text}\n\n" +
                               "ПЕРСОНАЛ:\n" +
                               $"• Всего сотрудников: {TotalStaffText.Text}\n" +
                               $"• Активных: {ActiveStaffText.Text}\n" +
                               $"• Средний стаж: {AvgExperienceText.Text}\n\n" +
                               "ЗАДАЧИ:\n" +
                               $"• Всего задач: {TotalTasksText.Text}\n" +
                               $"• В работе: {InProgressTasksText.Text}\n" +
                               $"• Завершено: {CompletedTasksText.Text}\n\n" +
                               "ВЫВОДЫ:\n" +
                               "• Показатели эффективности в пределах нормы\n" +
                               "• Рекомендуется оптимизация расходов\n" +
                               "• Необходимо увеличить сбор платежей";

                MessageBox.Show(report, "Аналитический отчет",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}