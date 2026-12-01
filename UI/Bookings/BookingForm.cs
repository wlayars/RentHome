using RentHome.Auth;
using RentHome.Models;
using RentHome.Repositories;
using RentHome.UI;

namespace RentHome.UI.Bookings;

public sealed class BookingForm : Form
{
    private readonly PropertyListing _property;
    private readonly CurrentUser _user;
    private readonly DateTimePicker _checkIn = new();
    private readonly DateTimePicker _checkOut = new();
    private readonly Label _nights = new();
    private readonly Label _price = new();
    private readonly Label _fee = new();
    private readonly Label _total = new();
    private readonly Button _submit = new();
    private readonly BookingRepository _repository = new();

    public BookingForm(PropertyListing property, CurrentUser user)
    {
        _property=property; _user=user;
        Text="RentHome — бронирование"; StartPosition=FormStartPosition.CenterParent;
        FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false;
        ClientSize=new Size(520,500); BackColor=Palette.Background; Font=new Font("Segoe UI",9.5F);
        BuildUi(); Recalculate();
    }

    private void BuildUi()
    {
        var header=new Panel{Dock=DockStyle.Top,Height=76,BackColor=Palette.Sidebar};
        header.Controls.Add(new Label{Text="Бронирование жилья",ForeColor=Color.White,Font=new Font("Segoe UI",17,FontStyle.Bold),Location=new Point(24,20),AutoSize=true});
        Controls.Add(header);
        var title=new Label{Text=_property.Title,Location=new Point(28,96),Size=new Size(460,44),Font=new Font("Segoe UI",12,FontStyle.Bold),ForeColor=Palette.Text}; Controls.Add(title);
        AddLabel("Дата заезда",28,155); AddLabel("Дата выезда",270,155);
        foreach(var picker in new[]{_checkIn,_checkOut}) { picker.Format=DateTimePickerFormat.Short; picker.MinDate=DateTime.Today; picker.Width=205; picker.Font=new Font("Segoe UI",10); }
        _checkIn.Location=new Point(28,183); _checkOut.Location=new Point(270,183);
        _checkIn.Value=DateTime.Today.AddDays(1); _checkOut.Value=DateTime.Today.AddDays(2);
        _checkIn.ValueChanged+=(_,_)=>{_checkOut.MinDate=_checkIn.Value.Date.AddDays(1); if(_checkOut.Value<=_checkIn.Value)_checkOut.Value=_checkOut.MinDate; Recalculate();};
        _checkOut.ValueChanged+=(_,_)=>Recalculate(); Controls.AddRange(new Control[]{_checkIn,_checkOut});
        var summary=new Panel{Location=new Point(28,235),Size=new Size(464,154),BackColor=Palette.Surface,Padding=new Padding(16)};
        summary.Paint+=(_,e)=>{using var pen=new Pen(Palette.Border);e.Graphics.DrawRectangle(pen,0,0,summary.Width-1,summary.Height-1);};
        AddSummary(summary,"Ночей:",_nights,15); AddSummary(summary,"Цена за ночь:",_price,48); AddSummary(summary,"Сервисный сбор (5%):",_fee,81); AddSummary(summary,"Итого:",_total,114,true);
        Controls.Add(summary);
        var note=new Label{Text="После отправки заявка получит статус «Ожидает подтверждения». Оплата на этом этапе не списывается.",Location=new Point(28,400),Size=new Size(464,38),ForeColor=Palette.Muted}; Controls.Add(note);
        _submit.Text="Отправить заявку"; _submit.Size=new Size(210,40); _submit.Location=new Point(282,447); _submit.BackColor=Palette.Accent; _submit.ForeColor=Color.White; _submit.FlatStyle=FlatStyle.Flat; _submit.FlatAppearance.BorderSize=0; _submit.Font=new Font("Segoe UI",9.5F,FontStyle.Bold); _submit.Click+=SubmitAsync; Controls.Add(_submit);
        var cancel=new Button{Text="Назад",Size=new Size(110,40),Location=new Point(160,447),FlatStyle=FlatStyle.Flat,BackColor=Palette.AccentLight,ForeColor=Palette.Accent}; cancel.Click+=(_,_)=>DialogResult=DialogResult.Cancel; Controls.Add(cancel);
    }
    private void AddLabel(string text,int x,int y)=>Controls.Add(new Label{Text=text,Location=new Point(x,y),AutoSize=true,ForeColor=Palette.Muted});
    private void AddSummary(Panel panel,string caption,Label value,int y,bool bold=false)
    {
        panel.Controls.Add(new Label{Text=caption,Location=new Point(14,y),Size=new Size(230,24),ForeColor=Palette.Muted,Font=new Font("Segoe UI",9.5F,bold?FontStyle.Bold:FontStyle.Regular)});
        value.Location=new Point(260,y);value.Size=new Size(170,24);value.TextAlign=ContentAlignment.MiddleRight;value.ForeColor=Palette.Text;value.Font=new Font("Segoe UI",9.5F,bold?FontStyle.Bold:FontStyle.Regular);panel.Controls.Add(value);
    }
    private void Recalculate()
    {
        int nights=Math.Max(1,(_checkOut.Value.Date-_checkIn.Value.Date).Days); decimal subtotal=_property.PricePerNight*nights; decimal fee=decimal.Round(subtotal*.05m,2);
        _nights.Text=nights.ToString();_price.Text=$"{_property.PricePerNight:N2} ₽";_fee.Text=$"{fee:N2} ₽";_total.Text=$"{subtotal+fee:N2} ₽";
    }
    private async void SubmitAsync(object? sender,EventArgs e)
    {
        _submit.Enabled=false;_submit.Text="Отправка...";
        try
        {
            int id=await _repository.CreateAsync(_property.PropertyId,_user.UserId,_checkIn.Value.Date,_checkOut.Value.Date);
            MessageBox.Show($"Заявка №{id} успешно создана. Статус: «Ожидает подтверждения».","RentHome",MessageBoxButtons.OK,MessageBoxIcon.Information);
            DialogResult=DialogResult.OK;Close();
        }
        catch(Exception ex){MessageBox.Show(ex.Message,"Не удалось создать бронирование",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        finally{if(!IsDisposed){_submit.Enabled=true;_submit.Text="Отправить заявку";}}
    }
}
