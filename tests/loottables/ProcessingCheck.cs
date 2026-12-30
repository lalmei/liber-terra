using System.Reflection;
using System.Reflection.Emit;
using LiberTerra.Storage;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

/// <summary>
/// Runs a pile on a recipe held by the game's own GroundStoredProcessable, set up the way Some Disassembly
/// Required 1.11.2 patches a normal book: shears, five seconds, one leather out, four parchment left.
/// </summary>
public static class ProcessingCheck
{
    public static void Run(Action<string, bool, string> check)
    {
        void Ok(string what, bool held) => check(what, held, "");

        var scene = new Scene(books: 2);
        scene.Tool = EnumTool.Knife;
        Ok("the wrong tool does not start", !scene.Start() && scene.Pile.BookCount == 2);

        scene.Tool = EnumTool.Shears;
        Ok("sneaking with shears starts on the top book", scene.Start());
        Ok("the cut runs until its time is up", scene.Step(1f) && !scene.Step(5.1f));

        scene.Pile.OnProcessingStop(1f, scene.Player, scene.Selection);
        Ok("stopping early costs nothing", scene.Pile.BookCount == 2 && scene.Given.Count == 0);

        scene.Start();
        scene.Pile.OnProcessingCancel(scene.Player);
        scene.Pile.OnProcessingStop(5.1f, scene.Player, scene.Selection);
        Ok("a cancelled cut cannot be finished", scene.Pile.BookCount == 2 && scene.Given.Count == 0);

        scene.Start();
        scene.Pile.OnProcessingStop(5.1f, scene.Player, scene.Selection);
        Ok("finishing takes one book and leaves the pile standing", scene.Pile.BookCount == 1 && !scene.Removed);
        Ok("leather and parchment both reach the player",
            scene.Given.SequenceEqual(["leather-normal-plain x1", "paper-parchment x4"]));
        Ok("and the shears wear by the recipe's cost, only once", scene.Wear.SequenceEqual([2]));
        Ok("no parchment is left behind as a book",
            scene.Pile.GetContentStacks().All(stack => stack.Collectible.Code.Path == "book-normal-brickred"));

        scene.Start();
        scene.Pile.OnProcessingStop(5.1f, scene.Player, scene.Selection);
        Ok("the last book clears the pile", scene.Pile.BookCount == 0 && scene.Removed);

        var contested = new Scene(books: 1);
        contested.Start();
        contested.Pile.Inventory[0].Itemstack = null;
        Ok("a book taken mid-cut ends the cut", !contested.Step(1f));
        contested.Pile.OnProcessingStop(5.1f, contested.Player, contested.Selection);
        Ok("and yields nothing, but still lowers the shears",
            contested.Given.Count == 0 && contested.StoppedAnimations.Contains("shears"));

        var plain = new Scene(books: 1, processable: false);
        Ok("without a processing mod shears do nothing", !plain.Start() && plain.Pile.BookCount == 1);

        var full = new Scene(books: 1) { PackFull = true };
        full.Start();
        full.Pile.OnProcessingStop(5.1f, full.Player, full.Selection);
        Ok("a full pack drops both on the ground",
            full.Dropped.SequenceEqual(["leather-normal-plain x1", "paper-parchment x4"]));
    }

    private sealed class Scene
    {
        public readonly BlockEntityBookPile Pile = new();
        public readonly List<string> Given = [];
        public readonly List<string> Dropped = [];
        public readonly List<int> Wear = [];
        public readonly List<string> StoppedAnimations = [];
        public readonly IPlayer Player;
        public readonly BlockSelection Selection = new()
        {
            Position = new BlockPos(1, 2, 3, 0), Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 0.1, 0.5)
        };

        public EnumTool Tool = EnumTool.Shears;
        public bool PackFull;
        public bool Removed;

        public Scene(int books, bool processable = true)
        {
            var hand = new DummySlot(new ItemStack(new TestShears(Wear) { Code = new AssetLocation("game", "shears-iron") }));
            var entity = new TestEntity(StoppedAnimations);
            entity.Controls.ShiftKey = true;

            var accessor = Fake.Of<IBlockAccessor>(("SetBlock", args =>
            {
                Removed |= (int)args[0]! == 0;
                return null;
            }));
            var world = Fake.Of<IWorldAccessor>(
                ("get_Side", _ => EnumAppSide.Server),
                ("get_BlockAccessor", _ => accessor),
                ("get_Rand", _ => new Random(1)),
                ("get_Claims", _ => Fake.Of<ILandClaimAPI>(("TryAccess", _ => true))),
                ("get_Logger", _ => Fake.Of<ILogger>()),
                ("SpawnItemEntity", args =>
                {
                    Dropped.Add(Describe((ItemStack)args[0]!));
                    return null;
                }));
            var api = Fake.Of<ICoreAPI>(
                ("get_Side", _ => EnumAppSide.Server),
                ("get_World", _ => world),
                ("get_Logger", _ => Fake.Of<ILogger>()),
                ("get_Event", _ => Fake.Of<IEventAPI>()));
            Fake.Set(world, "get_Api", _ => api);

            var inventories = Fake.Of<IPlayerInventoryManager>(
                ("get_ActiveTool", _ => Tool),
                ("get_ActiveHotbarSlot", _ => hand),
                ("TryGiveItemstack", args =>
                {
                    if (PackFull)
                    {
                        return false;
                    }

                    Given.Add(Describe((ItemStack)args[0]!));
                    return true;
                }));
            Player = TestPlayer.Create(entity, inventories);

            var book = MakeItem("book-normal-brickred");
            if (processable)
            {
                var behavior = new CollectibleBehaviorGroundStoredProcessable(book);
                behavior.Initialize(new JsonObject(JObject.Parse("""
                    { "processTime": 5, "tool": "shears", "toolDurabilityCost": 2, "processingAnimationCode": "shears" }
                    """)));
                behavior.ProcessedStacks =
                [
                    new BlockDropItemStack
                    {
                        Quantity = NatFloat.createUniform(1, 0),
                        ResolvedItemstack = new ItemStack(MakeItem("leather-normal-plain"))
                    }
                ];
                behavior.RemainingItem = new JsonItemStack
                {
                    Code = new AssetLocation("game", "paper-parchment"),
                    ResolvedItemstack = new ItemStack(MakeItem("paper-parchment"), 4)
                };
                book.CollectibleBehaviors = [behavior];
            }

            Pile.Api = api;
            Pile.Pos = Selection.Position;
            for (var i = 0; i < books; i++)
            {
                Pile.Inventory[i].Itemstack = new ItemStack(book);
            }
        }

        public bool Start() => Pile.OnPlayerInteract(Player, Selection);

        public bool Step(float seconds) => Pile.OnProcessingStep(seconds, Player, Selection);

        private static Item MakeItem(string code) => new() { Code = new AssetLocation("game", code) };

        private static string Describe(ItemStack stack) => $"{stack.Collectible.Code.Path} x{stack.StackSize}";
    }

    private sealed class TestShears(List<int> wear) : Item
    {
        public override void DamageItem(
            IWorldAccessor world, Entity byEntity, ItemSlot itemslot, int amount = 1, bool destroyOnZeroDurability = true) =>
            wear.Add(amount);
    }

    private sealed class TestEntity(List<string> stopped) : EntityPlayer
    {
        public override void StopAnimation(string code) => stopped.Add(code);
    }

    /// <summary>The members a pile reads off a player. <see cref="Create"/> completes the interface.</summary>
    public class TestPlayer
    {
        public virtual EntityPlayer Entity { get; private set; } = null!;
        public virtual IPlayerInventoryManager InventoryManager { get; private set; } = null!;
        public virtual string PlayerName => "tester";

        /// <summary>
        /// On 1.22 IPlayer has an internal member, so neither C# nor DispatchProxy can implement it.
        /// The emitted subclass asks the runtime for access, and throws from everything not above.
        /// </summary>
        public static IPlayer Create(EntityPlayer entity, IPlayerInventoryManager inventories)
        {
            var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("TestPlayers"), AssemblyBuilderAccess.Run);
            assembly.SetCustomAttribute(new CustomAttributeBuilder(
                typeof(System.Runtime.CompilerServices.IgnoresAccessChecksToAttribute).GetConstructor([typeof(string)])!,
                [typeof(IPlayer).Assembly.GetName().Name]));
            var type = assembly.DefineDynamicModule("TestPlayers")
                .DefineType("EmittedPlayer", TypeAttributes.Public, typeof(TestPlayer), [typeof(IPlayer)]);

            const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var member in typeof(IPlayer).GetMethods(All))
            {
                var parameters = member.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
                if (!member.IsAbstract || typeof(TestPlayer).GetMethod(member.Name, parameters) is not null)
                {
                    continue;
                }

                var stub = type.DefineMethod(
                    member.Name,
                    MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig,
                    member.ReturnType,
                    parameters);
                stub.GetILGenerator().ThrowException(typeof(NotSupportedException));
                type.DefineMethodOverride(stub, member);
            }

            var player = (TestPlayer)Activator.CreateInstance(type.CreateType())!;
            player.Entity = entity;
            player.InventoryManager = inventories;
            return (IPlayer)player;
        }
    }

    /// <summary>Interface stand-in: answers the members a case names and defaults the rest.</summary>
    public class Fake : DispatchProxy
    {
        private readonly Dictionary<string, System.Func<object?[], object?>> members = [];

        public static T Of<T>(params (string Name, System.Func<object?[], object?> Answer)[] answers) where T : class
        {
            var proxy = Create<T, Fake>();
            foreach (var (name, answer) in answers)
            {
                Set(proxy, name, answer);
            }

            return proxy;
        }

        public static void Set(object proxy, string name, System.Func<object?[], object?> answer) =>
            ((Fake)proxy).members[name] = answer;

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (members.TryGetValue(method!.Name, out var answer))
            {
                return answer(args ?? []);
            }

            var type = method.ReturnType;
            return type.IsValueType && type != typeof(void) ? Activator.CreateInstance(type) : null;
        }
    }
}

namespace System.Runtime.CompilerServices
{
    /// <summary>The runtime honours this by name; the framework just does not declare it.</summary>
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class IgnoresAccessChecksToAttribute(string assemblyName) : Attribute
    {
        public string AssemblyName { get; } = assemblyName;
    }
}
