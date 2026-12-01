using System.Threading;

namespace Tournament_manager.Models.Entities
{
    public class Team(string name)
    {
        private static int _nextId;

        public int Id { get; } = Interlocked.Increment(ref _nextId);
        public string Name { get; set; } = name;
    }


}
