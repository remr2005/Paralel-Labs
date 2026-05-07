using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
// 1000 10000
const long upperBound = 1000;
long totalSum = 0;
object sumLock = new object();

int prCount = Environment.ProcessorCount;
List<Tuple<long, long>> bounds = [];
List<Thread> threads = [];
long portion = upperBound / prCount;
long curBound = 0;

for (int i = 0; i < prCount; i++)
{
    long nextBound = (upperBound - curBound <= portion + 1) ? upperBound : curBound + portion;
    bounds.Add(new Tuple<long, long>(curBound + 1, nextBound));
    curBound = nextBound;
}

Stopwatch sw = new Stopwatch();
sw.Start();
for (long i = 0; i <= upperBound; i++)
{
    totalSum += i;
}
sw.Stop();
Console.WriteLine("Общая сумма (Single thread): " + totalSum + " Время выполнения: " + sw.ElapsedMilliseconds + " ms");

totalSum = 0;
sw = new Stopwatch();
sw.Start();
for (int i = 0; i < prCount; i++)
{
    threads.Add(new Thread(SumNumRange));
}
for (int i = 0; i < prCount; i++)
{
    threads[i].Start(bounds[i]);
}
foreach (Thread t in threads)
{
    t.Join();
}
sw.Stop();
Console.WriteLine("Общая сумма (Raw threads): " + totalSum + " Время выполнения: " + sw.ElapsedMilliseconds + " ms");

totalSum = 0;
sw = new Stopwatch();
sw.Start();
Parallel.For(0, prCount, i =>
{
    SumNumRange(bounds[i]);
});
sw.Stop();
Console.WriteLine("Общая сумма (Parallel.For): " + totalSum + " Время выполнения: " + sw.ElapsedMilliseconds + " ms");

void SumNumRange(object b)
{
    Tuple<long, long> localBounds = (Tuple<long, long>)b;
    long sum = 0;
    for (long j = localBounds.Item1; j <= localBounds.Item2; j++)
    {
        sum += j;
    }
    lock (sumLock)
    {
        totalSum += sum;
    }
}
// 10_000_000_000
// Общая сумма (Single thread): -5340232216128654848 Время выполнения: 54902 ms
// Общая сумма (Raw threads): -5340232256128654842 Время выполнения: 9672 ms
// Общая сумма (Parallel.For): -5340232256128654842 Время выполнения: 9684 ms
// 1_000_000_000
// Общая сумма (Single thread): 500000000500000000 Время выполнения: 5488 ms
// Общая сумма (Raw threads): 499999996500000006 Время выполнения: 977 ms
// Общая сумма (Parallel.For): 499999996500000006 Время выполнения: 982 ms
// 100_000_000
// Общая сумма (Single thread): 5000000050000000 Время выполнения: 482 ms
// Общая сумма (Raw threads): 4999999650000006 Время выполнения: 121 ms
// Общая сумма (Parallel.For): 4999999650000006 Время выполнения: 150 ms
// 10_000_000
// Общая сумма (Single thread): 50000005000000 Время выполнения: 53 ms
// Общая сумма (Raw threads): 49999965000006 Время выполнения: 13 ms
// Общая сумма (Parallel.For): 49999965000006 Время выполнения: 59 ms
// 1_000_000
// Общая сумма (Single thread): 500000500000 Время выполнения: 5 ms
// Общая сумма (Raw threads): 499996500006 Время выполнения: 4 ms
// Общая сумма (Parallel.For): 499996500006 Время выполнения: 40 ms
// 100_000
// Общая сумма (Single thread): 5000050000 Время выполнения: 0 ms
// Общая сумма (Raw threads): 4999650006 Время выполнения: 3 ms
// Общая сумма (Parallel.For): 4999650006 Время выполнения: 41 ms
// 10_000
// Общая сумма (Single thread): 50005000 Время выполнения: 0 ms
// Общая сумма (Raw threads): 49965006 Время выполнения: 3 ms
// Общая сумма (Parallel.For): 49965006 Время выполнения: 42 ms
// 1_000
// Общая сумма (Single thread): 500500 Время выполнения: 0 ms
// Общая сумма (Raw threads): 496506 Время выполнения: 3 ms
// Общая сумма (Parallel.For): 496506 Время выполнения: 42 ms