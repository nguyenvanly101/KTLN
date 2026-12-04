namespace HoTroDuLich.Web.Services;

/// <summary>
/// Tim thu tu di qua cac diem dung trong ngay sao cho tong thoi gian di chuyen nho nhat (bai toan nguoi du lich, TSP duong di).
/// Dau (diem xuat phat / diem vua di xong) va cuoi (diem ket thuc) co the co dinh hoac khong.
/// - n &lt;= 12 diem: quy hoach dong Held-Karp, chinh xac, O(n^2 * 2^n) (12 diem ~ 600 nghin phep tinh).
/// - n lon hon: lang gieng gan nhat tu moi diem bat dau + cai thien 2-opt, gan dung, O(n^3) moi vong.
/// Ma tran w co the khong doi xung (duong mot chieu): w[i,j] la chi phi tu i den j.
/// </summary>
public static class RouteOptimizer
{
 public const int ExactLimit=12;

 /// <summary>Tra ve thu tu toi uu cua <paramref name="stops"/> (chi so trong w) va tong chi phi.</summary>
 public static (int[] Order,double Cost) Solve(double[,] w,IReadOnlyList<int> stops,int head=-1,int tail=-1)
 {
  var n=stops.Count;
  if(n==0)return ([],0);
  if(n==1)return ([stops[0]],Cost(w,[stops[0]],head,tail));
  var order=n<=ExactLimit?HeldKarp(w,stops,head,tail):TwoOpt(w,NearestNeighbor(w,stops,head,tail),head,tail);
  return (order,Cost(w,order,head,tail));
 }

 public static double Cost(double[,] w,IReadOnlyList<int> order,int head=-1,int tail=-1)
 {
  double t=0;var prev=head;
  foreach(var k in order){if(prev>=0)t+=w[prev,k];prev=k;}
  if(tail>=0&&prev>=0)t+=w[prev,tail];
  return t;
 }

 /// <summary>dp[mask,j] = chi phi nho nhat di qua dung cac diem trong mask va dung o j.</summary>
 static int[] HeldKarp(double[,] w,IReadOnlyList<int> stops,int head,int tail)
 {
  var n=stops.Count;var full=1<<n;
  var dp=new double[full,n];var parent=new sbyte[full,n];
  for(var m=0;m<full;m++)for(var j=0;j<n;j++){dp[m,j]=double.PositiveInfinity;parent[m,j]=-1;}
  for(var j=0;j<n;j++)dp[1<<j,j]=head>=0?w[head,stops[j]]:0;
  for(var mask=1;mask<full;mask++)
   for(var j=0;j<n;j++)
   {
    if((mask&(1<<j))==0||double.IsPositiveInfinity(dp[mask,j]))continue;
    var cur=dp[mask,j];
    for(var k=0;k<n;k++)
    {
     if((mask&(1<<k))!=0)continue;
     var next=mask|(1<<k);var c=cur+w[stops[j],stops[k]];
     if(c<dp[next,k]){dp[next,k]=c;parent[next,k]=(sbyte)j;}
    }
   }
  var last=0;var best=double.PositiveInfinity;
  for(var j=0;j<n;j++){var c=dp[full-1,j]+(tail>=0?w[stops[j],tail]:0);if(c<best){best=c;last=j;}}
  var order=new int[n];var maskNow=full-1;var at=last;
  for(var pos=n-1;pos>=0;pos--){order[pos]=stops[at];var p=parent[maskNow,at];maskNow&=~(1<<at);at=p;}
  return order;
 }

 /// <summary>Thu moi diem lam diem dau (hoac bat dau tu head), moi buoc di den diem gan nhat chua qua; giu ket qua tot nhat.</summary>
 static int[] NearestNeighbor(double[,] w,IReadOnlyList<int> stops,int head,int tail)
 {
  int[]? best=null;var bestCost=double.PositiveInfinity;
  var starts=head>=0?new[]{-1}:Enumerable.Range(0,stops.Count).ToArray();
  foreach(var s in starts)
  {
   var left=new List<int>(stops);var order=new List<int>();var prev=head;
   if(s>=0){order.Add(stops[s]);left.Remove(stops[s]);prev=stops[s];}
   while(left.Count>0){var next=left.MinBy(k=>w[prev,k]);order.Add(next);left.Remove(next);prev=next;}
   var c=Cost(w,order,head,tail);if(c<bestCost){bestCost=c;best=order.ToArray();}
  }
  return best!;
 }

 /// <summary>Dao nguoc doan [i..j] neu lam giam tong chi phi; lap den khi khong cai thien duoc (tinh lai ca doan vi ma tran co the khong doi xung).</summary>
 static int[] TwoOpt(double[,] w,int[] order,int head,int tail)
 {
  var best=(int[])order.Clone();var bestCost=Cost(w,best,head,tail);var improved=true;var rounds=0;
  while(improved&&rounds++<50)
  {
   improved=false;
   for(var i=0;i<best.Length-1;i++)
    for(var j=i+1;j<best.Length;j++)
    {
     var cand=(int[])best.Clone();Array.Reverse(cand,i,j-i+1);
     var c=Cost(w,cand,head,tail);
     if(c<bestCost-1e-9){best=cand;bestCost=c;improved=true;}
    }
  }
  return best;
 }
}
