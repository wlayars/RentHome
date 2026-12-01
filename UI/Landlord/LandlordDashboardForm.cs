using RentHome.Auth;
using RentHome.Models;
using RentHome.Repositories;
using RentHome.UI.Gallery;
using RentHome.UI;

namespace RentHome.UI.Landlord;

public sealed class LandlordDashboardForm : UserControl
{
    private readonly CurrentUser _user;
    private readonly LandlordRepository _repo=new();
    private readonly DataGridView _properties=new();
    private readonly DataGridView _bookings=new();
    private readonly Label _summary=new(){AutoSize=true,ForeColor=Color.FromArgb(100,110,120),Padding=new Padding(0,8,0,8)};
    public LandlordDashboardForm(CurrentUser user)
    {
        _user=user;Dock=DockStyle.Fill;BackColor=Color.FromArgb(246,248,251);Padding=new Padding(24);
        var tabs=new TabControl{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9.5F)};
        var own=new TabPage("Мои объявления"){BackColor=BackColor};var requests=new TabPage("Входящие бронирования"){BackColor=BackColor};
        ConfigureGrid(_properties);ConfigureGrid(_bookings);
        var toolbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=54,WrapContents=false,Padding=new Padding(0,4,0,4)};
        toolbar.Controls.Add(MakeButton("＋ Добавить объект",async()=>await AddPropertyAsync()));
        toolbar.Controls.Add(MakeButton("Изменить",async()=>await EditPropertyAsync()));
        toolbar.Controls.Add(MakeButton("Фотогалерея",async()=>await OpenGalleryAsync()));
        toolbar.Controls.Add(MakeButton("Календарь аренды",async()=>await OpenAvailabilityCalendarAsync()));
        toolbar.Controls.Add(MakeButton("Финансы",async()=>await OpenFinanceAsync()));
        toolbar.Controls.Add(MakeButton("Удалить",async()=>await DeletePropertyAsync()));
        toolbar.Controls.Add(MakeButton("Обновить",async()=>await LoadPropertiesAsync()));
        own.Controls.Add(_properties);own.Controls.Add(_summary);_summary.Dock=DockStyle.Top;own.Controls.Add(toolbar);
        var requestBar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=54,Padding=new Padding(0,4,0,4)};
        requestBar.Controls.Add(MakeButton("✓ Подтвердить",async()=>await ChangeBookingAsync("Confirmed")));
        requestBar.Controls.Add(MakeButton("✕ Отклонить",async()=>await ChangeBookingAsync("Rejected")));
        requestBar.Controls.Add(MakeButton("Обновить",async()=>await LoadBookingsAsync()));
        requests.Controls.Add(_bookings);requests.Controls.Add(requestBar);
        tabs.TabPages.Add(own);tabs.TabPages.Add(requests);Controls.Add(tabs);
        Load+=async(_,_)=>{await LoadPropertiesAsync();await LoadBookingsAsync();};
    }
    private static void ConfigureGrid(DataGridView grid)
    {
        grid.Dock=DockStyle.Fill;grid.BackgroundColor=Color.White;grid.BorderStyle=BorderStyle.None;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;
        grid.ReadOnly=true;grid.MultiSelect=false;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowHeadersVisible=false;grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(235,240,245);grid.ColumnHeadersDefaultCellStyle.Font=new Font("Segoe UI",9,FontStyle.Bold);
        grid.DefaultCellStyle.Font=new Font("Segoe UI",9);grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(215,232,245);grid.DefaultCellStyle.SelectionForeColor=Color.FromArgb(30,45,60);grid.RowTemplate.Height=36;
    }
    private static Button MakeButton(string text,Func<Task> action)
    {
        var b=new Button{Text=text,AutoSize=true,Height=36,Padding=new Padding(12,0,12,0),FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=Color.FromArgb(45,75,100),Cursor=Cursors.Hand,Margin=new Padding(0,0,8,0)};
        b.FlatAppearance.BorderColor=Color.FromArgb(220,228,235);b.Click+=async(_,_)=>await action();return b;
    }
    private async Task LoadPropertiesAsync()
    {
        try{var list=await _repo.GetMyPropertiesAsync(_user.UserId);_properties.DataSource=list.Select(p=>new {p.PropertyId,p.Title,p.City,p.Address,Price=p.PricePerNight.ToString("N2")+" ₽",p.Rooms,p.Guests,Status=StatusText(p.ModerationStatus),_item=p}).ToList();if(_properties.Columns.Contains("_item"))_properties.Columns["_item"].Visible=false;_summary.Text=$"Всего объявлений: {list.Count}. Новые и изменённые объявления отправляются на модерацию.";}
        catch(Exception ex){ShowError(ex);}
    }
    private static string StatusText(string s)=>s switch{"Pending"=>"На модерации","Approved"=>"Опубликовано","Rejected"=>"Отклонено","Blocked"=>"Заблокировано",_=>s};
    private PropertyListing? SelectedProperty()=>_properties.CurrentRow?.DataBoundItem?.GetType().GetProperty("_item")?.GetValue(_properties.CurrentRow.DataBoundItem) as PropertyListing;
    private async Task AddPropertyAsync()=>await OpenEditorAsync(null);
    private async Task EditPropertyAsync(){var p=SelectedProperty();if(p==null){MessageBox.Show("Выберите объявление.");return;}await OpenEditorAsync(p);}
    private async Task OpenEditorAsync(PropertyListing? item)
    {
        using var form=new PropertyEditForm(item);if(form.ShowDialog(FindForm())!=DialogResult.OK)return;
        try{await _repo.SaveAsync(_user.UserId,item?.PropertyId,form.CityId,form.PropertyTitle,form.PropertyDescription,form.PropertyAddress,form.Price,form.Rooms,form.Guests,form.PhotoPath);await LoadPropertiesAsync();MessageBox.Show("Объявление сохранено и отправлено на модерацию.","RentHome",MessageBoxButtons.OK,MessageBoxIcon.Information);}
        catch(Exception ex){ShowError(ex);}
    }
    private Task OpenAvailabilityCalendarAsync()
    {
        var p = SelectedProperty();
        if (p == null) { MessageBox.Show("Выберите объявление."); return Task.CompletedTask; }
        using var form = new PropertyAvailabilityCalendarForm(p.PropertyId, _user.UserId, p.Title);
        ThemeManager.Apply(form);
        form.ShowDialog(FindForm());
        return Task.CompletedTask;
    }

    private Task OpenFinanceAsync()
    {
        using var form = new FinanceDashboardForm(_user.UserId);
        ThemeManager.Apply(form);
        form.ShowDialog(FindForm());
        return Task.CompletedTask;
    }

    private Task OpenGalleryAsync()
    {
        var p = SelectedProperty();
        if (p == null) { MessageBox.Show("Выберите объявление."); return Task.CompletedTask; }
        using var form = new PropertyGalleryManagerForm(p.PropertyId, _user);
        ThemeManager.Apply(form);
        form.ShowDialog(FindForm());
        return Task.CompletedTask;
    }
    private async Task DeletePropertyAsync()
    {
        var p=SelectedProperty();if(p==null){MessageBox.Show("Выберите объявление.");return;}
        if(MessageBox.Show($"Удалить объявление «{p.Title}»?","Подтверждение",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        try{await _repo.DeleteAsync(p.PropertyId,_user.UserId);await LoadPropertiesAsync();}catch(Exception ex){ShowError(ex);}
    }
    private async Task LoadBookingsAsync()
    {
        try{_bookings.DataSource=await _repo.GetIncomingBookingsAsync(_user.UserId);if(_bookings.Columns.Contains("№"))_bookings.Columns["№"].FillWeight=35;if(_bookings.Columns.Contains("Сумма, ₽"))_bookings.Columns["Сумма, ₽"].DefaultCellStyle.Format="N2";}
        catch(Exception ex){ShowError(ex);}
    }
    private async Task ChangeBookingAsync(string status)
    {
        if(_bookings.CurrentRow==null){MessageBox.Show("Выберите заявку.");return;}
        int id=Convert.ToInt32(_bookings.CurrentRow.Cells["№"].Value);
        try{await _repo.SetBookingStatusAsync(id,_user.UserId,status);await LoadBookingsAsync();MessageBox.Show(status=="Confirmed"?"Бронирование подтверждено.":"Заявка отклонена.");}
        catch(Exception ex){ShowError(ex);}
    }
    private void ShowError(Exception ex)=>MessageBox.Show(ex.Message,"RentHome",MessageBoxButtons.OK,MessageBoxIcon.Warning);
}
