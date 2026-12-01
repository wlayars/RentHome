using RentHome.Auth;
using RentHome.Models;
using RentHome.Repositories;
using RentHome.UI;

namespace RentHome.UI.Reviews;

public sealed class ReviewsForm : UserControl
{
    private readonly CurrentUser _user;
    private readonly ReviewRepository _repository = new();
    private readonly FlowLayoutPanel _list = new();
    private readonly ComboBox _booking = new();
    private readonly NumericUpDown _rating = new()
    {
        Minimum = 1, Maximum = 5, Value = 5, Width = 110,
        Font = new Font("Segoe UI", 10), TextAlign = HorizontalAlignment.Center
    };
    private readonly TextBox _reviewText = new()
    {
        Multiline = true, Height = 104, Dock = DockStyle.Fill,
        MaxLength = 2000, ScrollBars = ScrollBars.Vertical,
        Font = new Font("Segoe UI", 10), BorderStyle = BorderStyle.FixedSingle
    };
    private readonly Button _submit = new()
    {
        Text = "Опубликовать отзыв", Width = 205, Height = 42,
        FlatStyle = FlatStyle.Flat, BackColor = Palette.Accent,
        ForeColor = Color.FromArgb(8, 25, 25), Font = new Font("Segoe UI", 9, FontStyle.Bold),
        Cursor = Cursors.Hand
    };
    private readonly Label _status = new()
    {
        AutoSize = true, ForeColor = Palette.Muted,
        Font = new Font("Segoe UI", 9)
    };

    public ReviewsForm(CurrentUser user)
    {
        _user = user;
        Dock = DockStyle.Fill;
        BackColor = Palette.Background;
        Padding = new Padding(26, 22, 26, 20);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            BackColor = Palette.Background, Margin = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = BuildHeader(user.Role == "Tenant");
        var listHost = new Panel
        {
            Dock = DockStyle.Fill, AutoScroll = true,
            Padding = new Padding(0, 18, 8, 0), BackColor = Palette.Background
        };
        // Список занимает всю ширину области прокрутки. AutoSize здесь отключён:
        // иначе FlowLayoutPanel подгоняет ширину под содержимое и карточки сжимаются.
        _list.Dock = DockStyle.Top;
        _list.AutoSize = false;
        _list.FlowDirection = FlowDirection.TopDown;
        _list.WrapContents = false;
        _list.Margin = Padding.Empty;
        _list.Padding = Padding.Empty;
        _list.Width = 900;
        listHost.Controls.Add(_list);
        listHost.Resize += (_, _) => ResizeReviewList(listHost);

        root.Controls.Add(header, 0, 0);
        root.Controls.Add(listHost, 0, 1);
        Controls.Add(root);

        SizeChanged += (_, _) => ResizeReviewList(listHost);
        Load += async (_, _) => await ReloadAsync();
    }

    private Panel BuildHeader(bool isTenant)
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Palette.Surface,
            Padding = new Padding(22, 18, 22, 20),
            Margin = new Padding(0, 0, 0, 8)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = isTenant ? 9 : 2,
            BackColor = Palette.Surface,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < layout.RowCount; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var title = new Label
        {
            Text = isTenant ? "Отзывы и рейтинги" : "Отзывы об объектах",
            AutoSize = true,
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            ForeColor = Palette.Text,
            Margin = new Padding(0, 0, 0, 4)
        };
        layout.Controls.Add(title, 0, 0);

        var subtitle = new Label
        {
            Text = isTenant
                ? "Поделитесь впечатлениями после завершения аренды."
                : "Читайте отзывы гостей и отвечайте на них.",
            AutoSize = true,
            Font = new Font("Segoe UI", 9),
            ForeColor = Palette.Muted,
            Margin = new Padding(0, 0, 0, 18)
        };
        layout.Controls.Add(subtitle, 0, 1);

        if (isTenant)
        {
            var bookingLabel = FieldLabel("Объект аренды");
            bookingLabel.Margin = new Padding(0, 0, 0, 7);
            layout.Controls.Add(bookingLabel, 0, 2);

            _booking.Dock = DockStyle.Top;
            _booking.Height = 38;
            _booking.DropDownStyle = ComboBoxStyle.DropDownList;
            _booking.Font = new Font("Segoe UI", 10);
            _booking.BackColor = Palette.SurfaceElevated;
            _booking.ForeColor = Palette.Text;
            _booking.FlatStyle = FlatStyle.Flat;
            _booking.Margin = new Padding(0, 0, 0, 16);
            layout.Controls.Add(_booking, 0, 3);

            var ratingLabel = FieldLabel("Ваша оценка");
            ratingLabel.Margin = new Padding(0, 0, 0, 7);
            layout.Controls.Add(ratingLabel, 0, 4);

            var ratingPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Top,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Palette.Surface,
                Margin = new Padding(0, 0, 0, 16),
                Padding = Padding.Empty
            };
            _rating.BackColor = Palette.SurfaceElevated;
            _rating.ForeColor = Palette.Text;
            _rating.BorderStyle = BorderStyle.FixedSingle;
            _rating.Margin = new Padding(0, 0, 0, 0);
            ratingPanel.Controls.Add(_rating);
            var stars = new Label
            {
                Text = "★★★★★",
                AutoSize = true,
                ForeColor = Palette.Gold,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Margin = new Padding(12, 2, 0, 0)
            };
            ratingPanel.Controls.Add(stars);
            layout.Controls.Add(ratingPanel, 0, 5);

            var textLabel = FieldLabel("Ваш отзыв");
            textLabel.Margin = new Padding(0, 0, 0, 7);
            layout.Controls.Add(textLabel, 0, 6);

            _reviewText.Dock = DockStyle.Top;
            _reviewText.Height = 104;
            _reviewText.MinimumSize = new Size(0, 104);
            _reviewText.Margin = new Padding(0, 0, 0, 16);
            _reviewText.BackColor = Palette.SurfaceElevated;
            _reviewText.ForeColor = Palette.Text;
            layout.Controls.Add(_reviewText, 0, 7);

            var footer = new FlowLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Top,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Palette.Surface,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _submit.Margin = new Padding(0, 0, 16, 0);
            _submit.FlatAppearance.BorderSize = 0;
            _submit.Click += async (_, _) => await SubmitAsync();
            footer.Controls.Add(_submit);
            _status.Margin = new Padding(0, 12, 0, 0);
            footer.Controls.Add(_status);
            layout.Controls.Add(footer, 0, 8);

            header.SizeChanged += (_, _) =>
            {
                int fieldWidth = Math.Max(280, header.ClientSize.Width - header.Padding.Horizontal);
                _booking.Width = fieldWidth;
                _reviewText.Width = fieldWidth;
            };
        }

        header.Controls.Add(layout);
        return header;
    }

    private static Label FieldLabel(string text) => new()
    {
        Text = text, AutoSize = true, ForeColor = Palette.Text,
        Font = new Font("Segoe UI", 9, FontStyle.Bold)
    };

    private async Task ReloadAsync()
    {
        _list.SuspendLayout();
        _list.Controls.Clear();
        try
        {
            if (_user.Role == "Tenant")
            {
                var options = await _repository.GetBookingsToReviewAsync(_user.UserId);
                _booking.Items.Clear();
                foreach (var item in options) _booking.Items.Add(item);
                if (_booking.Items.Count > 0) _booking.SelectedIndex = 0;
                _booking.Enabled = options.Count > 0;
                _submit.Enabled = options.Count > 0;
                _status.Text = options.Count == 0
                    ? "Пока нет завершённых аренд, по которым можно оставить отзыв."
                    : "Можно оставить отзыв по завершённой аренде.";

                var mine = await _repository.GetMyReviewsAsync(_user.UserId);
                AddSection("Мои отзывы");
                if (mine.Count == 0) AddText("Вы пока не оставляли отзывов.");
                foreach (var review in mine) AddReviewCard(review, false);
            }
            else
            {
                var reviews = await _repository.GetReviewsForOwnerAsync(_user.UserId, _user.Role == "Admin");
                AddSection("Отзывы об объектах");
                if (reviews.Count == 0) AddText("Пока нет отзывов об объектах.");
                foreach (var review in reviews) AddReviewCard(review, true);
            }
        }
        catch (Exception ex)
        {
            AddText("Не удалось загрузить отзывы: " + ex.Message);
        }
        finally
        {
            _list.ResumeLayout(true);
            UpdateReviewListHeight();
        }
    }

    private async Task SubmitAsync()
    {
        if (_booking.SelectedItem is not ReviewBookingOption selected)
        {
            _status.Text = "Сначала выберите завершённую аренду.";
            return;
        }

        if (string.IsNullOrWhiteSpace(_reviewText.Text))
        {
            _status.Text = "Напишите несколько слов о проживании.";
            _reviewText.Focus();
            return;
        }

        _submit.Enabled = false;
        try
        {
            await _repository.CreateAsync(selected.BookingId, _user.UserId, (byte)_rating.Value, _reviewText.Text.Trim());
            _reviewText.Clear();
            _status.Text = "Отзыв опубликован.";
            await ReloadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "RentHome", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _submit.Enabled = true;
        }
    }

    private void AddSection(string text) =>
        _list.Controls.Add(new Label
        {
            Text = text, AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Palette.Text, Margin = new Padding(2, 8, 2, 14)
        });

    private void AddText(string text) =>
        _list.Controls.Add(new Label
        {
            Text = text, AutoSize = true, ForeColor = Palette.Muted,
            Font = new Font("Segoe UI", 9), Margin = new Padding(4, 4, 2, 14)
        });

    private void ResizeReviewList(Panel host)
    {
        int width = Math.Max(320, host.ClientSize.Width - host.Padding.Horizontal - 4);
        _list.Width = width;

        foreach (Control control in _list.Controls)
        {
            if (control is not Panel card) continue;
            card.Width = width;
            foreach (Control child in card.Controls)
            {
                switch (child.Name)
                {
                    case "reviewTitle":
                    case "reviewBody":
                    case "ownerReplyText":
                        child.Width = Math.Max(240, card.ClientSize.Width - 36);
                        break;
                    case "replyInput":
                        child.Width = Math.Max(150, card.ClientSize.Width - 154);
                        break;
                    case "replyButton":
                        child.Left = card.ClientSize.Width - 134;
                        break;
                }
            }
        }
        UpdateReviewListHeight();
    }

    private void UpdateReviewListHeight()
    {
        int height = 0;
        foreach (Control control in _list.Controls)
            height += control.Height + control.Margin.Vertical;
        _list.Height = Math.Max(1, height + 4);
    }

    private void AddReviewCard(PropertyReview review, bool allowReply)
    {
        int cardWidth = Math.Max(320, _list.ClientSize.Width - 4);
        string bodyText = string.IsNullOrWhiteSpace(review.ReviewText) ? "Без комментария" : review.ReviewText;
        var bodyFont = new Font("Segoe UI", 9);
        int bodyHeight = Math.Max(24, TextRenderer.MeasureText(bodyText, bodyFont,
            new Size(Math.Max(240, cardWidth - 36), 2000), TextFormatFlags.WordBreak).Height + 4);
        int replyTop = 80 + bodyHeight + 12;
        int cardHeight = allowReply ? replyTop + 54 : replyTop + 12;
        if (!allowReply && !string.IsNullOrWhiteSpace(review.OwnerReply))
        {
            int ownerReplyHeight = TextRenderer.MeasureText("Ответ владельца: " + review.OwnerReply, bodyFont,
                new Size(Math.Max(240, cardWidth - 36), 2000), TextFormatFlags.WordBreak).Height + 4;
            cardHeight += ownerReplyHeight + 12;
        }

        var card = new Panel
        {
            Width = cardWidth,
            Height = cardHeight,
            BackColor = Palette.Surface,
            Margin = new Padding(0, 0, 0, 12),
            Padding = new Padding(16),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Palette.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        string title = allowReply
            ? $"{review.PropertyTitle}  ·  {review.TenantName}"
            : review.PropertyTitle;
        card.Controls.Add(new Label
        {
            Name = "reviewTitle",
            Text = title,
            Location = new Point(16, 12),
            Size = new Size(cardWidth - 36, 25),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = Palette.Text,
            AutoEllipsis = true
        });
        card.Controls.Add(new Label
        {
            Text = $"Оценка: {review.Rating}/5    ·    {review.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}",
            Location = new Point(16, 43),
            AutoSize = true,
            ForeColor = Palette.Gold,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        });
        card.Controls.Add(new Label
        {
            Name = "reviewBody",
            Text = bodyText,
            Location = new Point(16, 72),
            Size = new Size(cardWidth - 36, bodyHeight),
            ForeColor = Palette.Text,
            Font = bodyFont,
            AutoSize = false
        });

        if (allowReply)
        {
            var input = new TextBox
            {
                Name = "replyInput",
                Location = new Point(16, replyTop),
                Width = cardWidth - 154,
                Height = 36,
                MaxLength = 2000,
                Text = review.OwnerReply ?? "",
                PlaceholderText = "Напишите ответ на отзыв",
                BackColor = Palette.SurfaceElevated,
                ForeColor = Palette.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
            };
            var reply = new Button
            {
                Name = "replyButton",
                Text = "Ответить",
                Location = new Point(cardWidth - 134, replyTop - 2),
                Size = new Size(116, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = Palette.AccentLight,
                ForeColor = Palette.Accent,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand
            };
            reply.FlatAppearance.BorderColor = Palette.Border;
            reply.Click += async (_, _) =>
            {
                reply.Enabled = false;
                try
                {
                    await _repository.ReplyAsync(review.ReviewId, _user.UserId, _user.Role == "Admin", input.Text);
                    await ReloadAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "RentHome", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                finally { reply.Enabled = true; }
            };
            card.Controls.Add(input);
            card.Controls.Add(reply);
        }
        else if (!string.IsNullOrWhiteSpace(review.OwnerReply))
        {
            int ownerReplyHeight = cardHeight - replyTop - 12;
            card.Controls.Add(new Label
            {
                Name = "ownerReplyText",
                Text = "Ответ владельца: " + review.OwnerReply,
                Location = new Point(16, replyTop),
                Size = new Size(cardWidth - 36, ownerReplyHeight),
                ForeColor = Palette.Muted,
                Font = new Font("Segoe UI", 9),
                AutoSize = false
            });
        }

        _list.Controls.Add(card);
    }

}
