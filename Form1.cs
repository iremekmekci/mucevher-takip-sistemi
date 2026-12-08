using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;
using NpgsqlTypes;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace databaseproje
{
    public partial class Form1 : Form
    {
        // PostgreSQL Bağlantı Nesnesi (connect adını verdik)
        NpgsqlConnection connect = new NpgsqlConnection(Environment.GetEnvironmentVariable("DBMS_PROJECT_CONNECTION_STRING"));
        public Form1()
        {
           
            InitializeComponent();

           
        }

        private void Form1_Load(object sender, EventArgs e)
        {
           

        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

       

        private void tabPage1_Click(object sender, EventArgs e)
        {

        }

        private void tabPage1_Click_1(object sender, EventArgs e)
        {

        }

        private void ListData()
        {
            try
            {
                // 🚨 Kontrol Ekleme: Bağlantı açıksa kapat
                if (connect.State == ConnectionState.Open)
                    connect.Close();

                connect.Open(); // Bağlantıyı aç

                string query = "SELECT personid, firstname, lastname, phone, email, customer, employee FROM person ORDER BY personid";

                NpgsqlDataAdapter adapt = new NpgsqlDataAdapter(query, connect);
                DataSet ds = new DataSet();
                adapt.Fill(ds);

                dataGridView1.DataSource = ds.Tables[0];
            }
            catch (Exception ex)
            {
                // Hata durumunda bile, bağlantının kapalı olduğundan emin olun
                if (connect.State == ConnectionState.Open)
                    connect.Close();

                MessageBox.Show("Veri listelenirken hata oluştu: " + ex.Message);
            }
            finally
            {
                // Bağlantıyı kapat
                if (connect.State == ConnectionState.Open)
                    connect.Close();
            }
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            // Bu metodu zaten ListData() olarak yukarıda tanımladık.
            // Butona tıkladığınızda sadece bu metodu çağırın.
            ListData();

        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            try
            {
                // Boş alan kontrolü
                if (string.IsNullOrWhiteSpace(textBox1.Text) ||
                    string.IsNullOrWhiteSpace(textBox2.Text) ||
                    string.IsNullOrWhiteSpace(textBox3.Text) ||
                    string.IsNullOrWhiteSpace(textBox4.Text) ||
                    string.IsNullOrWhiteSpace(textBox5.Text))
                {
                    MessageBox.Show("Lütfen tüm alanları doldurun.");
                    return;
                }

                // ROL SEÇİMİ ZORUNLU
                if (!radioButtonCustomer.Checked && !radioButtonEmployee.Checked)
                {
                    MessageBox.Show("Lütfen rol seçin (Customer / Employee).");
                    return;
                }

                bool isCustomer = radioButtonCustomer.Checked;
                bool isEmployee = radioButtonEmployee.Checked;

                if (connect.State == ConnectionState.Open)
                    connect.Close();

                connect.Open();

                string sql =
                    "INSERT INTO person (personid, firstname, lastname, phone, email, customer, employee) " +
                    "VALUES (@personid, @firstname, @lastname, @phone, @email, @customer, @employee)";

                using (NpgsqlCommand command = new NpgsqlCommand(sql, connect))
                {
                    command.Parameters.AddWithValue("@personid", int.Parse(textBox1.Text));
                    command.Parameters.AddWithValue("@firstname", textBox2.Text);
                    command.Parameters.AddWithValue("@lastname", textBox3.Text);
                    command.Parameters.AddWithValue("@phone", textBox4.Text);
                    command.Parameters.AddWithValue("@email", textBox5.Text);
                    command.Parameters.AddWithValue("@customer", isCustomer);
                    command.Parameters.AddWithValue("@employee", isEmployee);

                    command.ExecuteNonQuery();
                }

                MessageBox.Show("Kişi başarıyla eklendi.");
                ListData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ekleme hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open)
                    connect.Close();
            }

        }

        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                // Güncelleme için PersonID gerekli
                if (string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    MessageBox.Show("Lütfen güncellenecek kaydın Personel ID'sini (PersonID) girin.");
                    return;
                }

                connect.Open();

                // UPDATE sorgusu GÜNCELLENDİ: firstname, lastname, phone kullanılıyor
                string sql = "UPDATE person SET firstname = @firstname, lastname = @lastname, phone = @phone, email = @email " +
                             "WHERE personid = @personid";

                NpgsqlCommand command = new NpgsqlCommand(sql, connect);

                // Parametreler GÜNCELLENDİ
                command.Parameters.AddWithValue("@personid", int.Parse(textBox1.Text));
                command.Parameters.AddWithValue("@firstname", textBox2.Text);
                command.Parameters.AddWithValue("@lastname", textBox3.Text);
                command.Parameters.AddWithValue("@phone", textBox4.Text);
                command.Parameters.AddWithValue("@email", textBox5.Text);

                int affectedRows = command.ExecuteNonQuery();

                if (affectedRows > 0)
                {
                    MessageBox.Show("Personel bilgileri başarıyla güncellendi.");
                    ListData();
                }
                else
                {
                    MessageBox.Show("Güncellenecek Personel ID bulunamadı.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Güncelleme işlemi sırasında hata oluştu: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open)
                    connect.Close();
            }

        }

        private void button4_Click(object sender, EventArgs e)
        {
            try
            {
                // Silme işlemi için sadece PersonID (textBox1) gereklidir
                if (string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    MessageBox.Show("Lütfen silinecek kaydın Personel ID'sini (PersonID) girin.");
                    return;
                }

                // Kullanıcıya onay sorusu
                DialogResult dialogResult = MessageBox.Show("Bu kaydı silmek istediğinizden emin misiniz?", "Silme Onayı", MessageBoxButtons.YesNo);
                if (dialogResult == DialogResult.No) return;

                connect.Open();

                // DELETE sorgusu
                string sql = "DELETE FROM person WHERE personid = @personid";

                NpgsqlCommand command = new NpgsqlCommand(sql, connect);

                // Parametre
                command.Parameters.AddWithValue("@personid", int.Parse(textBox1.Text));

                int affectedRows = command.ExecuteNonQuery();

                if (affectedRows > 0)
                {
                    MessageBox.Show("Personel kaydı başarıyla silindi.");
                    ListData();
                }
                else
                {
                    MessageBox.Show("Silinecek Personel ID bulunamadı.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Silme işlemi sırasında hata oluştu: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open)
                    connect.Close();
            }
        }

        private void radioButtonEmployee_CheckedChanged(object sender, EventArgs e)
        {
            // istersen burada bir şey yaparsın, şimdilik boş
        }

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
        
        }

        private void btnProductList_Click(object sender, EventArgs e)
        {
            try
            {
                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                string query = "SELECT categoryid, productid, productname, unitprice, stockquantity " +
                               "FROM product ORDER BY productid";

                NpgsqlDataAdapter adapt = new NpgsqlDataAdapter(query, connect);
                DataSet ds = new DataSet();
                adapt.Fill(ds);

                dataGridView2.DataSource = ds.Tables[0];
            }
            catch (Exception ex)
            {
                MessageBox.Show("Listeleme hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }

        private void btnProductInsert_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtCategoryId.Text) ||
                    string.IsNullOrWhiteSpace(txtProductId.Text) ||
                    string.IsNullOrWhiteSpace(txtProductName.Text) ||
                    string.IsNullOrWhiteSpace(txtUnitPrice.Text) ||
                    string.IsNullOrWhiteSpace(txtStockQuantity.Text))
                {
                    MessageBox.Show("Lütfen tüm alanları doldurun.");
                    return;
                }

                if (!int.TryParse(txtCategoryId.Text, out int categoryId) ||
                    !int.TryParse(txtProductId.Text, out int productId) ||
                    !decimal.TryParse(txtUnitPrice.Text, out decimal unitPrice) ||
                    !int.TryParse(txtStockQuantity.Text, out int stockQty))
                {
                    MessageBox.Show("CategoryId/ProductId/StockQuantity sayı, UnitPrice ondalıklı olmalı.");
                    return;
                }

                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                string sql = @"INSERT INTO product (categoryid, productid, productname, unitprice, stockquantity)
                       VALUES (@categoryid, @productid, @productname, @unitprice, @stockquantity)";

                using (var cmd = new NpgsqlCommand(sql, connect))
                {
                    cmd.Parameters.AddWithValue("@categoryid", categoryId);
                    cmd.Parameters.AddWithValue("@productid", productId);
                    cmd.Parameters.AddWithValue("@productname", txtProductName.Text);
                    cmd.Parameters.AddWithValue("@unitprice", unitPrice);
                    cmd.Parameters.AddWithValue("@stockquantity", stockQty);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Ürün eklendi.");
                btnProductList_Click(sender, e); // listeyi yenile
            }
            catch (Exception ex)
            {
                MessageBox.Show("Insert hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }

        private void btnProductUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtProductId.Text))
                {
                    MessageBox.Show("Güncellemek için ProductId girin.");
                    return;
                }

                if (!int.TryParse(txtCategoryId.Text, out int categoryId) ||
                    !int.TryParse(txtProductId.Text, out int productId) ||
                    !decimal.TryParse(txtUnitPrice.Text, out decimal unitPrice) ||
                    !int.TryParse(txtStockQuantity.Text, out int stockQty))
                {
                    MessageBox.Show("CategoryId/ProductId/StockQuantity sayı, UnitPrice ondalıklı olmalı.");
                    return;
                }

                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                string sql = @"UPDATE product
                       SET categoryid=@categoryid,
                           productname=@productname,
                           unitprice=@unitprice,
                           stockquantity=@stockquantity
                       WHERE productid=@productid";

                using (var cmd = new NpgsqlCommand(sql, connect))
                {
                    cmd.Parameters.AddWithValue("@categoryid", categoryId);
                    cmd.Parameters.AddWithValue("@productname", txtProductName.Text);
                    cmd.Parameters.AddWithValue("@unitprice", unitPrice);
                    cmd.Parameters.AddWithValue("@stockquantity", stockQty);
                    cmd.Parameters.AddWithValue("@productid", productId);

                    int affected = cmd.ExecuteNonQuery();
                    MessageBox.Show(affected > 0 ? "Ürün güncellendi." : "ProductId bulunamadı.");
                }

                btnProductList_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Update hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }

        private void btnProductDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtProductId.Text))
                {
                    MessageBox.Show("Silmek için ProductId girin.");
                    return;
                }

                if (!int.TryParse(txtProductId.Text, out int productId))
                {
                    MessageBox.Show("ProductId sayı olmalı.");
                    return;
                }

                DialogResult dr = MessageBox.Show("Bu ürünü silmek istiyor musun?", "Silme", MessageBoxButtons.YesNo);
                if (dr == DialogResult.No) return;

                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                string sql = "DELETE FROM product WHERE productid=@productid";

                using (var cmd = new NpgsqlCommand(sql, connect))
                {
                    cmd.Parameters.AddWithValue("@productid", productId);
                    int affected = cmd.ExecuteNonQuery();
                    MessageBox.Show(affected > 0 ? "Ürün silindi." : "ProductId bulunamadı.");
                }

                btnProductList_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Delete hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }

        private void btnPaymentList_Click(object sender, EventArgs e)
        {
            try
            {
                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                string query = "SELECT paymentid, orderid, amount, paymentdate FROM payment ORDER BY paymentid";

                NpgsqlDataAdapter adapt = new NpgsqlDataAdapter(query, connect);
                DataSet ds = new DataSet();
                adapt.Fill(ds);

                dataGridView3.DataSource = ds.Tables[0];
            }
            catch (Exception ex)
            {
                MessageBox.Show("Payment listeleme hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }

        private void btnPaymentInsert_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(textBox6.Text) ||
                    string.IsNullOrWhiteSpace(textBox9.Text) ||
                    string.IsNullOrWhiteSpace(textBox8.Text) ||
                    string.IsNullOrWhiteSpace(textBox7.Text))
                {
                    MessageBox.Show("Lütfen tüm alanları doldurun.");
                    return;
                }

                if (!int.TryParse(textBox6.Text.Trim(), out int paymentId))
                {
                    MessageBox.Show("PaymentId sayı olmalı.");
                    return;
                }

                if (!int.TryParse(textBox9.Text.Trim(), out int orderId))
                {
                    MessageBox.Show("OrderId sayı olmalı.");
                    return;
                }

                // Amount: 250,00 / 250.00 ikisini de kabul et
                string amountText = textBox8.Text.Trim().Replace(",", ".");
                if (!decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
                {
                    MessageBox.Show("Amount sayısal olmalı. Örn: 250 veya 250,50");
                    return;
                }

                // Tarih: önerilen format yyyy-MM-dd
                if (!DateTime.TryParse(textBox7.Text.Trim(), out DateTime paymentDate))
                {
                    MessageBox.Show("PaymentDate tarih olmalı. Örn: 2025-12-15");
                    return;
                }

                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                // ✅ FK kontrolü: ORDER tablosunda orderId var mı?
                using (var checkCmd = new NpgsqlCommand(@"SELECT COUNT(*) FROM ""ORDER"" WHERE orderid=@oid", connect))
                {
                    checkCmd.Parameters.AddWithValue("@oid", orderId);
                    long cnt = (long)checkCmd.ExecuteScalar();

                    if (cnt == 0)
                    {
                        MessageBox.Show("Bu OrderId \"ORDER\" tablosunda yok. Önce sipariş eklemelisin.");
                        return;
                    }
                }

                string sql = @"INSERT INTO payment (paymentid, orderid, amount, paymentdate)
                       VALUES (@paymentid, @orderid, @amount, @paymentdate)";

                using (var cmd = new NpgsqlCommand(sql, connect))
                {
                    cmd.Parameters.Add("@paymentid", NpgsqlDbType.Integer).Value = paymentId;
                    cmd.Parameters.Add("@orderid", NpgsqlDbType.Integer).Value = orderId;
                    cmd.Parameters.Add("@amount", NpgsqlDbType.Numeric).Value = amount;
                    cmd.Parameters.Add("@paymentdate", NpgsqlDbType.Date).Value = paymentDate.Date;

                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Payment eklendi.");
                btnPaymentList_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Insert hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }

        }

        private void btnPaymentUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(textBox6.Text))
                {
                    MessageBox.Show("Güncellemek için PaymentId girin.");
                    return;
                }

                if (!int.TryParse(textBox6.Text, out int paymentId) ||
                    !int.TryParse(textBox9.Text, out int orderId) ||
                    !decimal.TryParse(textBox8.Text, out decimal amount) ||
                    !DateTime.TryParse(textBox7.Text, out DateTime paymentDate))
                {
                    MessageBox.Show("PaymentId/OrderId sayı olmalı, Amount sayısal olmalı, PaymentDate tarih olmalı (örn: 2025-12-15).");
                    return;
                }

                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                string sql = @"UPDATE payment
                       SET orderid=@orderid, amount=@amount, paymentdate=@paymentdate
                       WHERE paymentid=@paymentid";

                using (var cmd = new NpgsqlCommand(sql, connect))
                {
                    cmd.Parameters.AddWithValue("@orderid", orderId);
                    cmd.Parameters.AddWithValue("@amount", amount);
                    cmd.Parameters.AddWithValue("@paymentdate", paymentDate);
                    cmd.Parameters.AddWithValue("@paymentid", paymentId);

                    int affected = cmd.ExecuteNonQuery();
                    MessageBox.Show(affected > 0 ? "Payment güncellendi." : "PaymentId bulunamadı.");
                }

                btnPaymentList_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Update hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }

        private void btnPaymentDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(textBox6.Text))
                {
                    MessageBox.Show("Silmek için PaymentId girin.");
                    return;
                }

                if (!int.TryParse(textBox6.Text, out int paymentId))
                {
                    MessageBox.Show("PaymentId sayı olmalı.");
                    return;
                }

                var dr = MessageBox.Show("Bu ödemeyi silmek istiyor musun?", "Silme", MessageBoxButtons.YesNo);
                if (dr == DialogResult.No) return;

                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                string sql = "DELETE FROM payment WHERE paymentid=@paymentid";

                using (var cmd = new NpgsqlCommand(sql, connect))
                {
                    cmd.Parameters.AddWithValue("@paymentid", paymentId);
                    int affected = cmd.ExecuteNonQuery();
                    MessageBox.Show(affected > 0 ? "Payment silindi." : "PaymentId bulunamadı.");
                }

                btnPaymentList_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Delete hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }

       

        private void button5_Click(object sender, EventArgs e)
        {
            try
            {
                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                string query = "SELECT personid, username, passwordhash FROM personlogin ORDER BY personid";

                NpgsqlDataAdapter adapt = new NpgsqlDataAdapter(query, connect);
                DataSet ds = new DataSet();
                adapt.Fill(ds);

                dataGridView4.DataSource = ds.Tables[0];
            }
            catch (Exception ex)
            {
                MessageBox.Show("PersonLogin list hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }


        private void button8_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(textBox11.Text))
                {
                    MessageBox.Show("Silmek için PersonId girin.");
                    return;
                }

                if (!int.TryParse(textBox11.Text.Trim(), out int personId))
                {
                    MessageBox.Show("PersonId sayı olmalı.");
                    return;
                }

                var dr = MessageBox.Show("Bu PersonLogin kaydını silmek istiyor musun?", "Silme", MessageBoxButtons.YesNo);
                if (dr == DialogResult.No) return;

                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                string sql = "DELETE FROM personlogin WHERE personid=@personid";

                using (var cmd = new NpgsqlCommand(sql, connect))
                {
                    cmd.Parameters.AddWithValue("@personid", personId);
                    int affected = cmd.ExecuteNonQuery();
                    MessageBox.Show(affected > 0 ? "PersonLogin silindi." : "PersonId bulunamadı.");
                }

                button5_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Delete hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }

        private void button6_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(textBox11.Text) ||
                    string.IsNullOrWhiteSpace(textBox12.Text) ||
                    string.IsNullOrWhiteSpace(textBox13.Text))
                {
                    MessageBox.Show("Lütfen tüm alanları doldurun.");
                    return;
                }

                if (!int.TryParse(textBox11.Text.Trim(), out int personId))
                {
                    MessageBox.Show("PersonId sayı olmalı.");
                    return;
                }

                if (connect.State == ConnectionState.Open) connect.Close();
                connect.Open();

                // FK kontrolü: person var mı?
                using (var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM person WHERE personid=@pid", connect))
                {
                    checkCmd.Parameters.AddWithValue("@pid", personId);
                    long cnt = (long)checkCmd.ExecuteScalar();
                    if (cnt == 0)
                    {
                        MessageBox.Show("Bu PersonId person tablosunda yok. Önce person eklemelisin.");
                        return;
                    }
                }

                // Yeni UserID oluştur (mevcut max değerden +1)
                int newUserId = 1;
                using (var maxCmd = new NpgsqlCommand("SELECT COALESCE(MAX(userid), 0) + 1 FROM personlogin", connect))
                {
                    newUserId = Convert.ToInt32(maxCmd.ExecuteScalar());
                }

                string sql = @"INSERT INTO personlogin (userid, personid, username, passwordhash)
                       VALUES (@userid, @personid, @username, @passwordhash)";

                using (var cmd = new NpgsqlCommand(sql, connect))
                {
                    cmd.Parameters.AddWithValue("@userid", newUserId);
                    cmd.Parameters.AddWithValue("@personid", personId);
                    cmd.Parameters.AddWithValue("@username", textBox12.Text.Trim());
                    cmd.Parameters.AddWithValue("@passwordhash", textBox13.Text.Trim());
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("PersonLogin eklendi. UserID: " + newUserId);
                button5_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Insert hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open) connect.Close();
            }
        }

        private void button7_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(textBox11.Text))
                {
                    MessageBox.Show("Güncellemek için PersonId girin.");
                    return;
                }

                if (!int.TryParse(textBox11.Text.Trim(), out int personId))
                {
                    MessageBox.Show("PersonId sayı olmalı.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(textBox12.Text) ||
                    string.IsNullOrWhiteSpace(textBox13.Text))
                {
                    MessageBox.Show("Username ve PasswordHash boş olamaz.");
                    return;
                }

                if (connect.State == ConnectionState.Open)
                    connect.Close();

                connect.Open();

                string sql = @"UPDATE personlogin
                       SET username=@username,
                           passwordhash=@passwordhash
                       WHERE personid=@personid";

                using (NpgsqlCommand cmd = new NpgsqlCommand(sql, connect))
                {
                    cmd.Parameters.AddWithValue("@username", textBox12.Text.Trim());
                    cmd.Parameters.AddWithValue("@passwordhash", textBox13.Text.Trim());
                    cmd.Parameters.AddWithValue("@personid", personId);

                    int affected = cmd.ExecuteNonQuery();

                    if (affected > 0)
                    {
                        MessageBox.Show("PersonLogin güncellendi.");

                        // ✅ UPDATE BİTTİ → OTOMATİK LİSTELE
                        button5_Click(sender, e);
                        // veya: ListUserLogin();
                    }
                    else
                    {
                        MessageBox.Show("Bu PersonId için kayıt bulunamadı.");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Update hatası: " + ex.Message);
            }
            finally
            {
                if (connect.State == ConnectionState.Open)
                    connect.Close();
            }
        }

        private void textBox10_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
