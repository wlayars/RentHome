using RentHome.Auth;
using RentHome.Models;
using RentHome.Repositories;
using RentHome.UI;

namespace RentHome.UI.Bookings;

public sealed class MyBookingsForm : UserControl
{
    private readonly CurrentUser _user;
    private readonly BookingRepository _repository=new();
    private readonly FlowLayoutPanel _list=new();
    private readonly Label _status=new();
    public MyBookingsForm(CurrentUser user)
    {
        _user=user;Dock=DockStyle.Fill;BackColor=Palette.Background;
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(0,0,0,8)};
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
        root.Controls.Add(new Label{Text="Ваши поездки и заявки",Font=new Font("Segoe UI",15,FontStyle.Bold),ForeColor=Palette.Text,AutoSize=true},0,0);
        _list.Dock=DockStyle.Fill;_list.AutoScroll=true;_list.FlowDirection=FlowDirection.TopDown;_list.WrapContents=false;_list.BackColor=Palette.Background;
        root.Controls.Add(_list,0,1);_status.Dock=DockStyle.Fill;_status.ForeColor=Palette.Muted;root.Controls.Add(_status,0,2);Controls.Add(root);
        Load+=async(_,_)=>await ReloadAsync();
    }
    private async Task ReloadAsync()
    {
        _list.Controls.Clear();_status.Text="Загружаем бронирования...";
        try
        {
            List<BookingListing> items=await _repository.GetForTenantAsync(_user.UserId);
            foreach(var item in items) _list.Controls.Add(CreateCard(item));
            _status.Text=items.Count==0?"У вас пока нет бронирований.":$"Всего заявок: {items.Count}";
        }
        catch(Exception ex){_status.Text="Ошибка загрузки: "+ex.Message;}
    }
    private Control CreateCard(BookingListing item)
    {
        var card=new Panel{Width=Math.Max(650,Width-35),Height=166,BackColor=Palette.Surface,Margin=new Padding(0,0,0,12),Padding=new Padding(16)};
        card.Paint+=(_,e)=>{using var pen=new Pen(Palette.Border);e.Graphics.DrawRectangle(pen,0,0,card.Width-1,card.Height-1);};
        card.Controls.Add(new Label{Text=item.PropertyTitle,Location=new Point(16,12),Size=new Size(card.Width-40,26),Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Palette.Text});
        card.Controls.Add(new Label{Text=$"{item.City} · {item.Address}",Location=new Point(16,42),Size=new Size(card.Width-40,22),ForeColor=Palette.Muted});
        card.Controls.Add(new Label{Text=$"{item.CheckIn:dd.MM.yyyy} — {item.CheckOut:dd.MM.yyyy} · {item.Nights} ноч.",Location=new Point(16,72),Size=new Size(420,22),ForeColor=Palette.Text});
        card.Controls.Add(new Label{Text=$"Итого: {item.TotalPrice:N2} ₽",Location=new Point(16,104),Size=new Size(260,24),Font=new Font("Segoe UI",10,FontStyle.Bold),ForeColor=Palette.Accent});
        card.Controls.Add(new Label{Text=item.StatusDisplay,Location=new Point(440,72),Size=new Size(250,24),Font=new Font("Segoe UI",9.5F,FontStyle.Bold),ForeColor=item.Status=="Rejected"||item.Status=="Cancelled"?Color.Firebrick:Palette.Accent});
        if(item.Status=="Pending")
        {
            var cancel=new Button{Text="Отменить заявку",Size=new Size(142,30),Location=new Point(440,105),FlatStyle=FlatStyle.Flat,BackColor=Palette.AccentLight,ForeColor=Palette.Accent};
            cancel.Click+=async(_,_)=>{if(MessageBox.Show("Отменить эту заявку?","RentHome",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){try{await _repository.CancelAsync(item.BookingId,_user.UserId);await ReloadAsync();}catch(Exception ex){MessageBox.Show(ex.Message,"RentHome",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}};card.Controls.Add(cancel);
        }
        return card;
    }
}
