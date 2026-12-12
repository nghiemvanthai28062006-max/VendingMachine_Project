namespace AdminApp.Infrastructure;

/// <summary>Phần tử cho ComboBox: hiển thị Text, giá trị thật là Value (vd id, mã trạng thái, null = "Tất cả").</summary>
public sealed record ComboItem<T>(T Value, string Text)
{
    public override string ToString() => Text;
}
