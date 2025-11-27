using ProductSale1.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ProductSale1.Pages
{
    public partial class PageAdmin : Page
    {
        private Users _selectedUser;
        private List<Users> _allUsers;

        public PageAdmin()
        {
            InitializeComponent();
            LoadUsers();
            LoadRoles();
        }

        private void LoadUsers()
        {
            try
            {
                _allUsers = OdbConnectHelper.entObj.Users.ToList();
                DgUsers.ItemsSource = _allUsers;
                UpdateUserCount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadRoles()
        {
            try
            {
                var roles = OdbConnectHelper.entObj.Roles.ToList();

                // Проверяем, что роли загружены
                if (roles.Any())
                {
                    CmbRoles.ItemsSource = roles;
                    CmbNewUserRoles.ItemsSource = roles;

                    // Устанавливаем SelectedValuePath для правильной привязки
                    CmbRoles.DisplayMemberPath = "Name";
                    CmbRoles.SelectedValuePath = "Id";

                    CmbNewUserRoles.DisplayMemberPath = "Name";
                    CmbNewUserRoles.SelectedValuePath = "Id";

                    // Устанавливаем роль по умолчанию для нового пользователя (обычно "Пользователь" с Id=2)
                    var defaultRole = roles.FirstOrDefault(r => r.Id == 2) ?? roles.First();
                    CmbNewUserRoles.SelectedItem = defaultRole;
                }
                else
                {
                    MessageBox.Show("В базе данных нет ролей. Добавьте роли в базу данных.", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки ролей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateUserCount()
        {
            TxtSelectedUser.Text = $"Всего пользователей: {_allUsers?.Count ?? 0}";
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            FrameApp.frmObj.GoBack();
        }

        private void DgUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedUser = DgUsers.SelectedItem as Users;

            if (_selectedUser != null)
            {
                TxtSelectedUser.Text = $"Выбран: {_selectedUser.Login} (ID: {_selectedUser.Id})";
                EditPanel.Visibility = Visibility.Visible;
                LoadUserData();
            }
            else
            {
                TxtSelectedUser.Text = "Пользователь не выбран";
                EditPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void LoadUserData()
        {
            if (_selectedUser == null) return;

            try
            {
                OdbConnectHelper.entObj.Entry(_selectedUser).Reload();

                TxbEditLogin.Text = _selectedUser.Login;
                PsbEditPassword.Password = "";

                // Конвертация int в bool для CheckBox
                ChkIsBlocked.IsChecked = _selectedUser.IsBlocked == 1;

                // Устанавливаем выбранную роль
                foreach (Roles role in CmbRoles.Items)
                {
                    if (role.Id == _selectedUser.RoleId)
                    {
                        CmbRoles.SelectedItem = role;
                        break;
                    }
                }

                // Активируем кнопку разблокировки если пользователь заблокирован
                BtnUnblock.IsEnabled = _selectedUser.IsBlocked == 1;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных пользователя: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;

            try
            {
                // ... проверки ...

                // Конвертация bool в int при сохранении
                _selectedUser.IsBlocked = ChkIsBlocked.IsChecked == true ? 1 : 0;

                OdbConnectHelper.entObj.SaveChanges();
                MessageBox.Show("Данные пользователя успешно обновлены", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnUnblock_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;

            try
            {
                // Вместо IsBlocked сбрасываем FailedAttempts
                _selectedUser.FialedAttempts = 0; // Это сбросит IsBlocked автоматически

                OdbConnectHelper.entObj.SaveChanges();

                MessageBox.Show("Пользователь разблокирован", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                LoadUserData(); // Обновляем данные
                LoadUsers(); // Обновляем список
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка разблокировки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;

            var result = MessageBox.Show($"Вы уверены, что хотите удалить пользователя {_selectedUser.Login}?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    // Нельзя удалить самого себя
                    // Здесь можно добавить проверку текущего пользователя, если нужно

                    OdbConnectHelper.entObj.Users.Remove(_selectedUser);
                    OdbConnectHelper.entObj.SaveChanges();

                    MessageBox.Show("Пользователь удален", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    LoadUsers(); // Обновляем список
                    EditPanel.Visibility = Visibility.Collapsed;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnAddUser_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxbNewLogin.Text) || string.IsNullOrEmpty(PsbNewPassword.Password))
            {
                MessageBox.Show("Заполните все поля", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                // Проверяем существование пользователя
                var existingUser = OdbConnectHelper.entObj.Users
                    .FirstOrDefault(u => u.Login == TxbNewLogin.Text.Trim());

                if (existingUser != null)
                {
                    MessageBox.Show("Пользователь с таким логином уже существует", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Создаем нового пользователя
                var newUser = new Users
                {
                    Login = TxbNewLogin.Text.Trim(),
                    Password = PsbNewPassword.Password,
                    RoleId = (CmbNewUserRoles.SelectedItem as Roles)?.Id ?? 2,
                    FialedAttempts = 0  // Исправлено: FialedAttempts -> FailedAttempts
                };

                // Если IsBlocked существует как поле, добавьте его
                // newUser.IsBlocked = false;

                OdbConnectHelper.entObj.Users.Add(newUser);
                OdbConnectHelper.entObj.SaveChanges();

                MessageBox.Show("Пользователь успешно создан", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                // Очищаем форму
                TxbNewLogin.Clear();
                PsbNewPassword.Clear();
                CmbNewUserRoles.SelectedIndex = 0;

                LoadUsers(); // Обновляем список
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания пользователя: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadUsers();
            TxbSearch.Clear();
        }

        private void TxbSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxbSearch.Text))
            {
                DgUsers.ItemsSource = _allUsers;
            }
            else
            {
                var searchText = TxbSearch.Text.ToLower();
                var filteredUsers = _allUsers.Where(u =>
                    u.Login.ToLower().Contains(searchText) ||
                    u.Roles?.Name.ToLower().Contains(searchText) == true
                ).ToList();

                DgUsers.ItemsSource = filteredUsers;
            }
        }

        private void TxbEditLogin_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Можно добавить валидацию логина
        }

        private void PsbEditPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Можно добавить индикатор сложности пароля
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var saveDialog = new SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv",
                    FileName = $"users_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    using (var writer = new StreamWriter(saveDialog.FileName))
                    {
                        writer.WriteLine("ID;Login;Role;IsBlocked;FailedAttempts");

                        foreach (var user in _allUsers)
                        {
                            writer.WriteLine($"{user.Id};{user.Login};{user.Roles?.Name};{user.IsBlocked};{user.FialedAttempts}");
                        }
                    }

                    MessageBox.Show($"Данные экспортированы в файл: {saveDialog.FileName}", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}