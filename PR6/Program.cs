#nullable disable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Module06Practical
{
    //Задание 1:Стратегия

    public enum ServiceClass
    {
        Economy,
        Business
    }

    public class TravelParameters
    {
        public double Distance { get; set; }
        public int Passengers { get; set; }
        public ServiceClass TravelClass { get; set; }
        public bool HasDiscount { get; set; }
    }

    public interface ICostCalculationStrategy
    {
        double CalculateCost(TravelParameters parameters);
    }

    public class AirplaneStrategy : ICostCalculationStrategy
    {
        public double CalculateCost(TravelParameters p)
        {
            double baseRate = 0.5;
            double cost = p.Distance * baseRate * p.Passengers;
            if (p.TravelClass == ServiceClass.Business) cost *= 2.5;
            if (p.HasDiscount) cost *= 0.8;
            return cost;
        }
    }

    public class TrainStrategy : ICostCalculationStrategy
    {
        public double CalculateCost(TravelParameters p)
        {
            double baseRate = 0.2;
            double cost = p.Distance * baseRate * p.Passengers;
            if (p.TravelClass == ServiceClass.Business) cost *= 1.5;
            if (p.HasDiscount) cost *= 0.7;
            return cost;
        }
    }

    public class BusStrategy : ICostCalculationStrategy
    {
        public double CalculateCost(TravelParameters p)
        {
            double baseRate = 0.1;
            double cost = p.Distance * baseRate * p.Passengers;
            if (p.TravelClass == ServiceClass.Business) cost *= 1.2;
            if (p.HasDiscount) cost *= 0.9;
            return cost;
        }
    }

    public class BookingContext
    {
        private ICostCalculationStrategy _strategy;

        public void SetStrategy(ICostCalculationStrategy strategy)
        {
            _strategy = strategy;
        }

        public double CalculateTripCost(TravelParameters parameters)
        {
            if (_strategy == null) throw new InvalidOperationException("Strategy not set.");
            return _strategy.CalculateCost(parameters);
        }
    }

    //Задание 2:Наблюдатель

    public class Stock
    {
        public string Symbol { get; set; }
        public double Price { get; set; }
    }

    public interface IObserver
    {
        Task UpdateAsync(Stock stock);
    }

    public interface ISubject
    {
        void Subscribe(string symbol, IObserver observer);
        void Unsubscribe(string symbol, IObserver observer);
        Task NotifyAsync(Stock stock);
    }

    public class StockExchange : ISubject
    {
        private Dictionary<string, List<IObserver>> _subscribers = new Dictionary<string, List<IObserver>>();
        private Dictionary<string, Stock> _stocks = new Dictionary<string, Stock>();

        public void AddStock(string symbol, double initialPrice)
        {
            _stocks[symbol] = new Stock { Symbol = symbol, Price = initialPrice };
            _subscribers[symbol] = new List<IObserver>();
        }

        public void Subscribe(string symbol, IObserver observer)
        {
            if (_subscribers.ContainsKey(symbol))
            {
                _subscribers[symbol].Add(observer);
                Console.WriteLine($"[LOG] Observer subscribed to {symbol}");
            }
        }

        public void Unsubscribe(string symbol, IObserver observer)
        {
            if (_subscribers.ContainsKey(symbol))
            {
                _subscribers[symbol].Remove(observer);
                Console.WriteLine($"[LOG] Observer unsubscribed from {symbol}");
            }
        }

        public async Task NotifyAsync(Stock stock)
        {
            if (_subscribers.ContainsKey(stock.Symbol))
            {
                var tasks = new List<Task>();
                foreach (var observer in _subscribers[stock.Symbol])
                {
                    tasks.Add(observer.UpdateAsync(stock));
                }
                await Task.WhenAll(tasks);
            }
        }

        public async Task ChangePriceAsync(string symbol, double newPrice)
        {
            if (_stocks.ContainsKey(symbol))
            {
                _stocks[symbol].Price = newPrice;
                Console.WriteLine($"[LOG] Stock {symbol} price changed to {newPrice}");
                await NotifyAsync(_stocks[symbol]);
            }
        }
    }

    public class TradingRobot : IObserver
    {
        private double _buyThreshold;
        private double _sellThreshold;

        public TradingRobot(double buyThreshold, double sellThreshold)
        {
            _buyThreshold = buyThreshold;
            _sellThreshold = sellThreshold;
        }

        public async Task UpdateAsync(Stock stock)
        {
            await Task.Run(() =>
            {
                if (stock.Price <= _buyThreshold)
                {
                    Console.WriteLine($"TradingRobot: BUYING {stock.Symbol} at {stock.Price}");
                }
                else if (stock.Price >= _sellThreshold)
                {
                    Console.WriteLine($"TradingRobot: SELLING {stock.Symbol} at {stock.Price}");
                }
            });
        }
    }

    public class HumanBroker : IObserver
    {
        public async Task UpdateAsync(Stock stock)
        {
            await Task.Run(() =>
            {
                Console.WriteLine($"HumanBroker: Notified that {stock.Symbol} is now {stock.Price}");
            });
        }
    }

    class Program
    {
        static async Task Main(string[] args)
        {
            BookingContext booking = new BookingContext();
            TravelParameters trip = new TravelParameters
            {
                Distance = 1000,
                Passengers = 2,
                TravelClass = ServiceClass.Economy,
                HasDiscount = true
            };

            booking.SetStrategy(new AirplaneStrategy());
            Console.WriteLine($"Plane cost: {booking.CalculateTripCost(trip)}");

            booking.SetStrategy(new TrainStrategy());
            Console.WriteLine($"Train cost: {booking.CalculateTripCost(trip)}");

            booking.SetStrategy(new BusStrategy());
            Console.WriteLine($"Bus cost: {booking.CalculateTripCost(trip)}");

            Console.WriteLine();

            StockExchange exchange = new StockExchange();
            exchange.AddStock("AAPL", 150.0);
            exchange.AddStock("GOOGL", 2800.0);

            TradingRobot robot = new TradingRobot(145.0, 160.0);
            HumanBroker broker = new HumanBroker();

            exchange.Subscribe("AAPL", robot);
            exchange.Subscribe("AAPL", broker);
            exchange.Subscribe("GOOGL", broker);

            await exchange.ChangePriceAsync("AAPL", 165.0);
            await exchange.ChangePriceAsync("AAPL", 140.0);
            await exchange.ChangePriceAsync("GOOGL", 2850.0);

            Console.ReadKey();
        }
    }
}