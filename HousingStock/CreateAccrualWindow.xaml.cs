using System;
using System.Data.SqlClient;
using System.Windows;

namespace HousingStock
{
    public partial class CreateAccrualWindow : Window
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";

        public CreateAccrualWindow()
        {
            InitializeComponent();
            LoadOwners();
            PeriodTextBox.Text = DateTime.Now.ToString("MM.yyyy");
        }

        private void LoadOwners()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = "SELECT ID, Name_owner FROM Owners ORDER BY Name_owner";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        OwnerComboBox.Items.Clear();
                        OwnerComboBox.Items.Add(new { Id = 0, Name = "-- Выберите владельца --" });

                        while (reader.Read())
                        {
                            OwnerComboBox.Items.Add(new
                            {
                                Id = reader["ID"],
                                Name = reader["Name_owner"].ToString()
                            });
                        }

                        OwnerComboBox.SelectedIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки владельцев: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (OwnerComboBox.SelectedIndex == 0)
                {
                    MessageBox.Show("Выберите владельца", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrEmpty(PeriodTextBox.Text))
                {
                    MessageBox.Show("Введите период", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!decimal.TryParse(AmountTextBox.Text, out decimal amount) || amount <= 0)
                {
                    MessageBox.Show("Введите корректную сумму", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                dynamic selectedOwner = OwnerComboBox.SelectedItem;
                int ownerId = (int)selectedOwner.Id;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        INSERT INTO Payment (ID_owner, Period, Accrued, [Paid for]) 
                        VALUES (@OwnerId, @Period, @Amount, 0)";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@OwnerId", ownerId);
                        command.Parameters.AddWithValue("@Period", PeriodTextBox.Text);
                        command.Parameters.AddWithValue("@Amount", amount);
                        command.ExecuteNonQuery();
                    }

                    // Также обновляем таблицу Debt
                    string serviceType = (ServiceComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString();
                    UpdateDebt(connection, ownerId, amount, serviceType);
                }

                MessageBox.Show("Начисление успешно создано", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания начисления: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateDebt(SqlConnection connection, int ownerId, decimal amount, string serviceType)
        {
            try
            {
                // Проверяем, есть ли уже запись для этого владельца
                string checkQuery = "SELECT COUNT(*) FROM Debt WHERE ID_owner = @OwnerId";
                using (SqlCommand checkCmd = new SqlCommand(checkQuery, connection))
                {
                    checkCmd.Parameters.AddWithValue("@OwnerId", ownerId);
                    int exists = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (exists > 0)
                    {
                        // Обновляем существующую запись
                        string updateQuery = @"
                            UPDATE Debt 
                            SET 
                                Water = CASE WHEN @ServiceType = 'Водоснабжение' THEN ISNULL(Water, 0) + @Amount ELSE Water END,
                                [Electric power] = CASE WHEN @ServiceType = 'Электроснабжение' THEN ISNULL([Electric power], 0) + @Amount ELSE [Electric power] END
                            WHERE ID_owner = @OwnerId";

                        using (SqlCommand updateCmd = new SqlCommand(updateQuery, connection))
                        {
                            updateCmd.Parameters.AddWithValue("@OwnerId", ownerId);
                            updateCmd.Parameters.AddWithValue("@Amount", (double)amount);
                            updateCmd.Parameters.AddWithValue("@ServiceType", serviceType ?? "Водоснабжение");
                            updateCmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        // Создаем новую запись
                        string insertQuery = @"
                            INSERT INTO Debt (ID_owner, Water, [Electric power]) 
                            VALUES (
                                @OwnerId, 
                                CASE WHEN @ServiceType = 'Водоснабжение' THEN @Amount ELSE 0 END,
                                CASE WHEN @ServiceType = 'Электроснабжение' THEN @Amount ELSE 0 END
                            )";

                        using (SqlCommand insertCmd = new SqlCommand(insertQuery, connection))
                        {
                            insertCmd.Parameters.AddWithValue("@OwnerId", ownerId);
                            insertCmd.Parameters.AddWithValue("@Amount", (double)amount);
                            insertCmd.Parameters.AddWithValue("@ServiceType", serviceType ?? "Водоснабжение");
                            insertCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления задолженности: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}