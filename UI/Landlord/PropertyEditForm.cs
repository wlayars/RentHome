using RentHome.Data;
using RentHome.Models;
using RentHome.Repositories;
using Microsoft.Data.SqlClient;
using System.Data;

namespace RentHome.UI.Landlord;

public sealed class PropertyEditForm : Form
{
    private readonly ComboBox _city=new() { DropDownStyle=ComboBoxStyle.DropDownList, Width=360 };
    private readonly TextBox _title=new() { Width=360, MaxLength=180 };
    private readonly TextBox _address=new() { Width=360, MaxLength=300 };
    private readonly TextBox _description=new() { Width=360, Height=105, Multiline=true, ScrollBars=ScrollBars.Vertical };
    private readonly NumericUpDown _price=new() { Width=160, Minimum=1, Maximum=10000000, DecimalPlaces=2, Value=3000, ThousandsSeparator=true };
    private readonly NumericUpDown _rooms=new() { Width=100, Minimum=1, Maximum=255, Value=1 };
    private readonly NumericUpDown _guests=new() { Width=100, Minimum=1, Maximum=255, Value=2 };
    private readonly Label _photoLabel=new() { AutoSize=true, MaximumSize=new Size(330,0), Text="Фото не выбрано" };
    private string? _photoPath;
    private readonly PropertyListing? _item;
    public PropertyEditForm(PropertyListing? item=null)
    {
        _item=item; Text=item==null?"Новое объявление":"Редактирование объявления"; StartPosition=FormStartPosition.CenterParent;
        FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; ClientSize=new Size(540,650); BackColor=Color.White;
        var root=new TableLayoutPanel { Dock=DockStyle.Fill, Padding=new Padding(26), ColumnCount=1, RowCount=0, AutoScroll=true, BackColor=Color.White };
        Controls.Add(root);
        AddLabel(root,"Название объекта"); root.Controls.Add(_title);
        AddLabel(root,"Город"); root.Controls.Add(_city);
        AddLabel(root,"Адрес"); root.Controls.Add(_address);
        AddLabel(root,"Описание"); root.Controls.Add(_description);
        AddLabel(root,"Цена за ночь, ₽"); root.Controls.Add(_price);
        var nums=new FlowLayoutPanel { AutoSize=true, FlowDirection=FlowDirection.LeftToRight, WrapContents=false, Width=450 };
        nums.Controls.Add(new Label{Text="Комнат",AutoSize=true,Padding=new Padding(0,8,6,0)}); nums.Controls.Add(_rooms);
        nums.Controls.Add(new Label{Text="Гостей",AutoSize=true,Padding=new Padding(14,8,6,0)}); nums.Controls.Add(_guests); root.Controls.Add(nums);
        AddLabel(root,"Главная фотография");
        var photoRow=new FlowLayoutPanel{AutoSize=true,Width=450}; var pick=new Button{Text="Выбрать фото",AutoSize=true}; pick.Click+=(_,_)=>PickPhoto(); photoRow.Controls.Add(pick); photoRow.Controls.Add(_photoLabel); root.Controls.Add(photoRow);
        var buttons=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.RightToLeft,Width=450,Padding=new Padding(0,18,0,0)};
        var save=new Button{Text="Сохранить",Width=120,Height=38,BackColor=Color.FromArgb(45,105,145),ForeColor=Color.White,FlatStyle=FlatStyle.Flat}; save.Click+=async(_,_)=>await SaveAsync();
        var cancel=new Button{Text="Отмена",Width=100,Height=38}; cancel.Click+=(_,_)=>DialogResult=DialogResult.Cancel;
        buttons.Controls.Add(save); buttons.Controls.Add(cancel); root.Controls.Add(buttons);
        Load+=async(_,_)=>await LoadCitiesAsync();
        if(item!=null){_title.Text=item.Title;_address.Text=item.Address;_description.Text=item.Description;_price.Value=Math.Min(_price.Maximum,Math.Max(_price.Minimum,item.PricePerNight));_rooms.Value=item.Rooms;_guests.Value=item.Guests;_photoPath=item.MainPhotoPath;_photoLabel.Text=Path.GetFileName(item.MainPhotoPath??"");}
    }
    private static void AddLabel(Control parent,string text)=>parent.Controls.Add(new Label{Text=text,AutoSize=true,Font=new Font("Segoe UI",9,FontStyle.Bold),Padding=new Padding(0,12,0,5)});
    private async Task LoadCitiesAsync()
    {
        try{var repo=new LandlordRepository();var cities=await repo.GetCitiesAsync();_city.Items.AddRange(cities.Cast<object>().ToArray());if(_item!=null)_city.SelectedItem=_item.City;if(_city.SelectedIndex<0&&_city.Items.Count>0)_city.SelectedIndex=0;}
        catch(Exception ex){MessageBox.Show("Не удалось загрузить города: "+ex.Message,"RentHome",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private void PickPhoto()
    {
        using var dialog=new OpenFileDialog{Title="Выберите фотографию",Filter="Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.webp"};
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        try{string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RentHome","PropertyImages");Directory.CreateDirectory(folder);string ext=Path.GetExtension(dialog.FileName);string name=Guid.NewGuid().ToString("N")+ext;string target=Path.Combine(folder,name);File.Copy(dialog.FileName,target,true);_photoPath=target;_photoLabel.Text=Path.GetFileName(target);}
        catch(Exception ex){MessageBox.Show("Не удалось скопировать фото: "+ex.Message);}
    }
    private async Task SaveAsync()
    {
        try
        {
            if(_city.SelectedItem==null)throw new InvalidOperationException("В справочнике нет городов.");
            await using var cn=DbConnectionFactory.CreateConnection();await cn.OpenAsync();
            await using var cmd=new SqlCommand("SELECT CityId FROM dbo.Cities WHERE Name=@Name",cn);cmd.Parameters.Add("@Name",SqlDbType.NVarChar,100).Value=_city.Text;int cityId=Convert.ToInt32(await cmd.ExecuteScalarAsync());
            // Ownership is enforced in the repository; the current user id is supplied by the host form.
            CityId=cityId; DialogResult=DialogResult.OK;
        }
        catch(Exception ex){MessageBox.Show(ex.Message,"RentHome",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    public int CityId {get;private set;}
    public string PropertyTitle=>_title.Text; public string PropertyAddress=>_address.Text; public string PropertyDescription=>_description.Text;
    public decimal Price=>_price.Value; public int Rooms=>(int)_rooms.Value; public int Guests=>(int)_guests.Value; public string? PhotoPath=>_photoPath;
}
