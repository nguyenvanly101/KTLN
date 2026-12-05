using System.Text;

namespace HoTroDuLich.Web.Services;

/// <summary>
/// Ma QR toi gian (che do byte, muc sua loi M, phien ban 1-6, toi da 106 byte) ve thanh SVG, khong can thu vien ngoai.
/// Dung cho duong dan xac minh bien ban su co. Theo ISO/IEC 18004: Reed-Solomon tren GF(256) da thuc 0x11D, chon mat na co diem phat thap nhat.
/// </summary>
public static class QrSvg
{
 // Phien ban 1-6, muc M: so tu ma du lieu, so tu ma sua loi moi khoi, so khoi (cac khoi bang nhau).
 static readonly int[] DataWords = [0, 16, 28, 44, 64, 86, 108];
 static readonly int[] EcPerBlock = [0, 10, 16, 26, 18, 24, 16];
 static readonly int[] Blocks = [0, 1, 1, 1, 2, 2, 4];

 public static string? Render(string text)
 {
  var bytes = Encoding.UTF8.GetBytes(text);
  var version = Enumerable.Range(1, 6).FirstOrDefault(v => 4 + 8 + bytes.Length * 8 <= DataWords[v] * 8);
  if (version == 0) return null;
  var size = 17 + 4 * version;
  var m = new bool[size, size]; var fn = new bool[size, size];
  void Set(int x, int y, bool dark) { m[y, x] = dark; fn[y, x] = true; }

  // Mau chuc nang: duong dinh thoi, ba o dinh vi (kem vien trang), o can chinh, cho dinh dang.
  for (var i = 0; i < size; i++) { Set(6, i, i % 2 == 0); Set(i, 6, i % 2 == 0); }
  foreach (var (cx, cy) in new[] { (3, 3), (size - 4, 3), (3, size - 4) })
   for (var dy = -4; dy <= 4; dy++)
    for (var dx = -4; dx <= 4; dx++)
    {
     int x = cx + dx, y = cy + dy;
     if (x < 0 || y < 0 || x >= size || y >= size) continue;
     var d = Math.Max(Math.Abs(dx), Math.Abs(dy));
     Set(x, y, d != 2 && d != 4);
    }
  if (version >= 2)
  {
   var p = size - 7;
   for (var dy = -2; dy <= 2; dy++) for (var dx = -2; dx <= 2; dx++) Set(p + dx, p + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
  }
  Format(Set, size, 0);

  // Du lieu: che do byte (0100), do dai 8 bit, noi dung, ket thuc, dem 0xEC 0x11.
  var bits = new List<bool>();
  void Put(int value, int n) { for (var i = n - 1; i >= 0; i--) bits.Add(((value >> i) & 1) != 0); }
  Put(4, 4); Put(bytes.Length, 8);
  foreach (var b in bytes) Put(b, 8);
  var cap = DataWords[version] * 8;
  Put(0, Math.Min(4, cap - bits.Count));
  while (bits.Count % 8 != 0) bits.Add(false);
  for (var pad = 0xEC; bits.Count < cap; pad ^= 0xEC ^ 0x11) Put(pad, 8);
  var data = new byte[DataWords[version]];
  for (var i = 0; i < bits.Count; i++) if (bits[i]) data[i >> 3] |= (byte)(0x80 >> (i & 7));

  // Chia khoi, tinh ma sua loi, xen ke.
  var nb = Blocks[version]; var per = data.Length / nb; var ec = EcPerBlock[version];
  var gen = Generator(ec);
  var dataBlocks = new List<byte[]>(); var ecBlocks = new List<byte[]>();
  for (var b = 0; b < nb; b++) { var block = data.Skip(b * per).Take(per).ToArray(); dataBlocks.Add(block); ecBlocks.Add(Remainder(block, gen)); }
  var all = new List<byte>();
  for (var i = 0; i < per; i++) foreach (var blk in dataBlocks) all.Add(blk[i]);
  for (var i = 0; i < ec; i++) foreach (var blk in ecBlocks) all.Add(blk[i]);

  // Dat bit theo duong zic-zac tu goc duoi phai, bo cot 6.
  var k = 0; var total = all.Count * 8;
  for (var right = size - 1; right >= 1; right -= 2)
  {
   if (right == 6) right = 5;
   for (var vert = 0; vert < size; vert++)
    for (var j = 0; j < 2; j++)
    {
     var x = right - j; var upward = ((right + 1) & 2) == 0; var y = upward ? size - 1 - vert : vert;
     if (fn[y, x] || k >= total) continue;
     m[y, x] = ((all[k >> 3] >> (7 - (k & 7))) & 1) != 0; k++;
    }
  }

  // Chon mat na co diem phat thap nhat.
  bool[,]? best = null; var bestScore = int.MaxValue;
  for (var mask = 0; mask < 8; mask++)
  {
   var t = (bool[,])m.Clone();
   for (var y = 0; y < size; y++)
    for (var x = 0; x < size; x++)
     if (!fn[y, x] && Mask(mask, x, y)) t[y, x] = !t[y, x];
   Format((x, y, d) => t[y, x] = d, size, mask);
   var score = Penalty(t, size);
   if (score < bestScore) { bestScore = score; best = t; }
  }

  var q = 4; var n = size + 2 * q;
  var sb = new StringBuilder();
  sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {n} {n}\" shape-rendering=\"crispEdges\" role=\"img\" aria-label=\"Mã QR xác minh\"><path fill=\"#fff\" d=\"M0 0h{n}v{n}H0z\"/><path fill=\"#000\" d=\"");
  for (var y = 0; y < size; y++) for (var x = 0; x < size; x++) if (best![y, x]) sb.Append($"M{x + q} {y + q}h1v1h-1z");
  sb.Append("\"/></svg>");
  return sb.ToString();
 }

 static bool Mask(int mask, int x, int y) => mask switch
 {
  0 => (x + y) % 2 == 0, 1 => y % 2 == 0, 2 => x % 3 == 0, 3 => (x + y) % 3 == 0,
  4 => (x / 3 + y / 2) % 2 == 0, 5 => x * y % 2 + x * y % 3 == 0, 6 => (x * y % 2 + x * y % 3) % 2 == 0, _ => ((x + y) % 2 + x * y % 3) % 2 == 0
 };

 /// <summary>15 bit dinh dang (muc M = 00, mat na) BCH(15,5), ghi hai ban va o toi co dinh.</summary>
 static void Format(Action<int, int, bool> set, int size, int mask)
 {
  var data = mask; var rem = data;
  for (var i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
  var bits = ((data << 10) | rem) ^ 0x5412;
  bool Bit(int i) => ((bits >> i) & 1) != 0;
  for (var i = 0; i <= 5; i++) set(8, i, Bit(i));
  set(8, 7, Bit(6)); set(8, 8, Bit(7)); set(7, 8, Bit(8));
  for (var i = 9; i < 15; i++) set(14 - i, 8, Bit(i));
  for (var i = 0; i < 8; i++) set(size - 1 - i, 8, Bit(i));
  for (var i = 8; i < 15; i++) set(8, size - 15 + i, Bit(i));
  set(8, size - 8, true);
 }

 static int Mul(int a, int b)
 {
  var r = 0;
  for (var i = 7; i >= 0; i--) { r = (r << 1) ^ ((r >> 7) * 0x11D); r ^= ((b >> i) & 1) * a; }
  return r;
 }

 static byte[] Generator(int degree)
 {
  var g = new byte[degree]; g[degree - 1] = 1; var root = 1;
  for (var i = 0; i < degree; i++)
  {
   for (var j = 0; j < g.Length; j++) { g[j] = (byte)Mul(g[j], root); if (j + 1 < g.Length) g[j] ^= g[j + 1]; }
   root = Mul(root, 2);
  }
  return g;
 }

 static byte[] Remainder(byte[] data, byte[] gen)
 {
  var r = new byte[gen.Length];
  foreach (var b in data)
  {
   var factor = b ^ r[0];
   Array.Copy(r, 1, r, 0, r.Length - 1); r[^1] = 0;
   for (var i = 0; i < r.Length; i++) r[i] ^= (byte)Mul(gen[i], factor);
  }
  return r;
 }

 static int Penalty(bool[,] t, int size)
 {
  var score = 0; var dark = 0;
  for (var pass = 0; pass < 2; pass++)
   for (var a = 0; a < size; a++)
   {
    var run = 0; var prev = false;
    var line = new bool[size];
    for (var b = 0; b < size; b++)
    {
     var v = pass == 0 ? t[a, b] : t[b, a]; line[b] = v;
     if (b > 0 && v == prev) run++; else { if (run >= 5) score += run - 2; run = 1; }
     prev = v;
    }
    if (run >= 5) score += run - 2;
    // Mau giong o dinh vi: 1011101 co 4 o trang mot ben.
    for (var b = 0; b + 11 <= size; b++)
    {
     bool P(int o, bool want) => line[b + o] == want;
     var core = P(4, true) && P(5, false) && P(6, true) && P(7, true) && P(8, true) && P(9, false) && P(10, true);
     var core2 = P(0, true) && P(1, false) && P(2, true) && P(3, true) && P(4, true) && P(5, false) && P(6, true);
     if (core && P(0, false) && P(1, false) && P(2, false) && P(3, false)) score += 40;
     if (core2 && P(7, false) && P(8, false) && P(9, false) && P(10, false)) score += 40;
    }
   }
  for (var y = 0; y < size; y++)
   for (var x = 0; x < size; x++)
   {
    if (t[y, x]) dark++;
    if (x + 1 < size && y + 1 < size && t[y, x] == t[y, x + 1] && t[y, x] == t[y + 1, x] && t[y, x] == t[y + 1, x + 1]) score += 3;
   }
  var total = size * size;
  score += (Math.Abs(dark * 20 - total * 10) + total - 1) / total * 10 - 10;
  return score;
 }
}
