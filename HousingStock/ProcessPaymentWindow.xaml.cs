using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace HousingStock
{
    public partial class ProcessPaymentWindow : Window
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";

        public class DebtItem
        {
            public int DebtID { get; set; }
            public string OwnerName { get; set; }
            public string Address { get; set; }
            public decimal WaterDebt { get; set; }
            public decimal ElectricityDebt { get; set; }
            public decimal TotalDebt { get; set; }
        }

        public ProcessPaymentWindow()
        {
            InitializeComponent();
            DatePicker.SelectedDate = DateTime.Now;
            LoadDebts();
        }

        private void LoadDebts()
        {
            try
            {
                List<DebtItem> debts = new List<DebtItem>();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string sql = @"
                        SELECT 
                            d.ID as DebtID,
                            o.Name_owner as OwnerName,
                            ISNULL(a.Adress, 'Не указан') as Address,
                            ISNULL(d.Water, 0) as WaterDebt,
                            ISNULL(d.[Electric power], 0) as ElectricityDebt,
                            ISNULL(d.Water, 0) + ISNULL(d.[Electric power], 0) as TotalDebt
                        FROM Debt d
                        INNER JOIN Owners o ON d.ID_owner = o.ID
                        LEFT JOIN Apartment a ON o.Adress = a.ID
                        WHERE ISNULL(d.Water, 0) + ISNULL(d.[Electric power], 0) > 0
                        ORDER BY TotalDebt DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            debts.Add(new DebtItem
                            {
                                DebtID = Convert.ToInt32(reader["DebtID"]),
                                OwnerName = reader["OwnerName"].ToString(),
                                Address = reader["Address"].ToString(),
                                WaterDebt = Convert.ToDecimal(reader["WaterDebt"]),
                                ElectricityDebt = Convert.ToDecimal(reader["ElectricityDebt"]),
                                TotalDebt = Convert.ToDecimal(reader["TotalDebt"])
                            });
                        }
                    }
                }

                DebtsList.ItemsSource = debts;

                if (debts.Count > 0)
                {
                    DebtsList.SelectedIndex = 0;
                    UpdateSelectedInfo();
                }
                else
                {
                    SelectedDebtor.Text = "Нет задолженностей";
                    TotalDebt.Text = "0 руб.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки задолженностей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateSelectedInfo()
        {
            var item = DebtsList.SelectedItem as DebtItem;
            if (item != null)
            {
                SelectedDebtor.Text = $"{item.OwnerName}\n{item.Address}";
                TotalDebt.Text = $"{item.TotalDebt:N2} руб.";
            }
            else
            {
                SelectedDebtor.Text = "Не выбрано";
                TotalDebt.Text = "0 руб.";
            }
        }

        private void DebtsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSelectedInfo();
        }

        private void ProcessButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var item = DebtsList.SelectedItem as DebtItem;
                if (item == null)
                {
                    MessageBox.Show("Выберите задолженность для оплаты", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!decimal.TryParse(AmountTextBox.Text, out decimal amount) || amount <= 0)
                {
                    MessageBox.Show("Введите корректную сумму оплаты", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    AmountTextBox.Focus();
                    return;
                }

                if (amount > item.TotalDebt)
                {
                    MessageBox.Show($"Сумма оплаты не может превышать задолженность ({item.TotalDebt:N2} руб.)",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    AmountTextBox.Focus();
                    return;
                }

                if (MethodComboBox.SelectedItem == null)
                {
                    MessageBox.Show("Выберите способ оплаты", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (DatePicker.SelectedDate == null)
                {
                    MessageBox.Show("Выберите дату оплаты", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Подтверждение
                string method = (MethodComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
                var result = MessageBox.Show(
                    $"Подтвердите обработку платежа:\n\n" +
                    $"Владелец: {item.OwnerName}\n" +
                    $"Адрес: {item.Address}\n" +
                    $"Сумма: {amount:N2} руб.\n" +
                    $"Способ оплаты: {method}\n" +
                    $"Дата: {DatePicker.SelectedDate.Value:dd.MM.yyyy}",
                    "Подтверждение оплаты",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    SavePayment(item, amount, method);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обработки платежа: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SavePayment(DebtItem item, decimal amount, string method)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Получаем ID владельца
                    string sqlOwner = "SELECT ID_owner FROM Debt WHERE ID = @DebtID";
                    int ownerId;

                    using (SqlCommand cmdOwner = new SqlCommand(sqlOwner, conn))
                    {
                        cmdOwner.Parameters.AddWithValue("@DebtID", item.DebtID);
                        object result = cmdOwner.ExecuteScalar();
                        if (result == null || result == DBNull.Value)
                        {
                            throw new Exception("Владелец не найден");
                        }
                        ownerId = Convert.ToInt32(result);
                    }

                    // Добавляем платеж
                    string sqlPayment = @"
                        INSERT INTO Payment (ID_owner, Period, Accrued, [Paid for]) 
                        VALUES (@OwnerId, @Period, 0, @Amount)";

                    using (SqlCommand cmdPayment = new SqlCommand(sqlPayment, conn))
                    {
                        cmdPayment.Parameters.AddWithValue("@OwnerId", ownerId);
                        cmdPayment.Parameters.AddWithValue("@Period", DatePicker.SelectedDate.Value.ToString("MM.yyyy"));
                        cmdPayment.Parameters.AddWithValue("@Amount", (double)amount);
                        cmdPayment.ExecuteNonQuery();
                    }

                    // Обновляем задолженность
                    UpdateDebt(conn, item.DebtID, amount);

                    MessageBox.Show($"Платеж успешно обработан!\n\n" +
                                  $"Сумма: {amount:N2} руб.\n" +
                                  $"Способ: {method}\n" +
                                  $"Остаток: {(item.TotalDebt - amount):N2} руб.",
                                  "Успех",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Information);

                    // Очищаем и обновляем
                    AmountTextBox.Clear();
                    LoadDebts();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка сохранения платежа: {ex.Message}", ex);
            }
        }

        private void UpdateDebt(SqlConnection conn, int debtId, decimal amount)
        {
            // Получаем текущую задолженность
            string sqlGet = "SELECT Water, [Electric power] FROM Debt WHERE ID = @DebtID";
            double water = 0, electricity = 0;

            using (SqlCommand cmdGet = new SqlCommand(sqlGet, conn))
            {
                cmdGet.Parameters.AddWithValue("@DebtID", debtId);
                using (var reader = cmdGet.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        water = reader["Water"] != DBNull.Value ? Convert.ToDouble(reader["Water"]) : 0;
                        electricity = reader["Electric power"] != DBNull.Value ? Convert.ToDouble(reader["Electric power"]) : 0;
                    }
                }
            }

            double remaining = (double)amount;

            // Гасим воду
            if (water > 0)
            {
                if (remaining >= water)
                {
                    remaining -= water;
                    water = 0;
                }
                else
                {
                    water -= remaining;
                    remaining = 0;
                }
            }

            // Гасим электричество
            if (remaining > 0 && electricity > 0)
            {
                if (remaining >= electricity)
                {
                    remaining -= electricity;
                    electricity = 0;
                }
                else
                {
                    electricity -= remaining;
                    remaining = 0;
                }
            }

            // Обновляем
            string sqlUpdate = "UPDATE Debt SET Water = @Water, [Electric power] = @Electricity WHERE ID = @DebtID";

            using (SqlCommand cmdUpdate = new SqlCommand(sqlUpdate, conn))
            {
                cmdUpdate.Parameters.AddWithValue("@DebtID", debtId);
                cmdUpdate.Parameters.AddWithValue("@Water", water);
                cmdUpdate.Parameters.AddWithValue("@Electricity", electricity);
                cmdUpdate.ExecuteNonQuery();
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadDebts();
            MessageBox.Show("Список обновлен", "Обновление",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}