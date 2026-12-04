namespace Sudoku.Tests;

public class LogicSolverTests
{
    /// <summary>
    /// A well-known very hard puzzle (Arto Inkala's) that none of the techniques can finish.
    /// </summary>
    public const string Unsolvable =
        "800000000003600000070090200050007000000045700000100030001000068008500010090000400";

    /// <summary>
    /// 9×9 puzzles (from the generator) whose hardest step is each technique, with their solutions.
    /// </summary>
    public static TheoryData<Technique, string, string> PuzzlesByTechnique()
    {
        return new TheoryData<Technique, string, string>
        {
            {
                Technique.HiddenSingle,
                "001000540060504000050900680900140825006000010005287906070620350080450090500010060",
                "791862543268534179354971682937146825826395417415287936179628354682453791543719268"
            },
            {
                Technique.NakedSingle,
                "263809150040000902950032000028600700406300000000000804005900000100000080002050006",
                "263849157841576932957132648528694713416387529379215864635928471194763285782451396"
            },
            {
                Technique.LockedCandidates,
                "001000040060500000050900000900040025006000010000287006070020300080400090500010060",
                "791862543268534179354971682937146825826395417415287936179628354682453791543719268"
            },
            {
                Technique.NakedPair,
                "840000103090000070600003005006100000014000700000604020053800040000090008000310007",
                "845726193392581476671943285726159834514238769938674521153867942267495318489312657"
            },
            {
                Technique.HiddenPair,
                "000050900000410620300009700000000061002500000009000078010300000070900000064001000",
                "426758913798413625351629784537894261182576439649132578215347896873965142964281357"
            },
            {
                Technique.NakedTriple,
                "013040080002001000700050200000002600000000003154000000000090007000000061000584000",
                "913247586582961374746358219837412695269875143154639728328196457495723861671584932"
            },
            {
                Technique.HiddenTriple,
                "008040003050200086400500070006080000002000000030407009100000340007000000000109067",
                "218746593759213486463598172946385721572961834831427659195672348627834915384159267"
            },
            {
                Technique.XWing,
                "106070504050000000700300900800090720004000080000002100007015600080000000500003007",
                "126978534359426871748351962863194725214567389975832146437215698681749253592683417"
            },
            {
                Technique.Swordfish,
                "900002008502600100000000070050080002010004007008200410800009000070000600094500000",
                "967132548542678139381945276459781362216354987738296415823469751175823694694517823"
            },
            {
                Technique.XYWing,
                "200071056006000098050090200007000000380400000000000420000040000010527003000008060",
                "249871356736254198158396247427965831385412679961783425873649512614527983592138764"
            },
        };
    }

    [Theory]
    [MemberData(nameof(PuzzlesByTechnique))]
    public void Solve_FindsSolutionAndHardestTechnique(
        Technique technique,
        string puzzle,
        string solution
    )
    {
        var solver = new LogicSolver(TestGrids.Parse(puzzle));

        Assert.True(solver.Solve(Technique.XYWing));
        Assert.Equal(technique, solver.Hardest);
        Assert.Equal(TestGrids.Parse(solution), solver.Values);
    }

    [Theory]
    [MemberData(nameof(PuzzlesByTechnique))]
    public void Solve_StopsWithoutTheNeededTechnique(
        Technique technique,
        string puzzle,
        string solution
    )
    {
        if (technique == Technique.HiddenSingle)
        {
            return;
        }
        var solver = new LogicSolver(TestGrids.Parse(puzzle));

        Assert.False(solver.Solve(technique - 1));
        AssertAgreesWith(TestGrids.Parse(solution), solver.Values);
        Assert.Contains(0, solver.Values);
    }

    [Fact]
    public void Solve_SolvedGridNeedsNoTechnique()
    {
        var solver = new LogicSolver(TestGrids.Solution);

        Assert.True(solver.Solve(Technique.HiddenSingle));
        Assert.Null(solver.Hardest);
    }

    [Fact]
    public void Solve_OnlyMakesSoundDeductionsOnAPuzzleItCannotFinish()
    {
        int[] puzzle = TestGrids.Parse(Unsolvable);
        var solver = new LogicSolver(puzzle);

        Assert.False(solver.Solve(Technique.XYWing));
        // The cells it filled still leave the puzzle's one solution.
        Assert.Equal(1, SudokuGenerator.CountSolutions(solver.Values, 2));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Solve_AgreesWithTheSolutionOnGeneratedPuzzles(int seed)
    {
        (int[] puzzle, int[] solution) = SudokuGenerator.Generate(
            SudokuLayout.Classic,
            Difficulty.Master,
            new Random(seed)
        );
        var solver = new LogicSolver(puzzle);

        solver.Solve(Technique.XYWing);

        AssertAgreesWith(solution, solver.Values);
    }

    [Fact]
    public void Solve_GivesUpOnContradictoryPuzzle()
    {
        // Row 0 holds 1-7, and column 8 holds 8 and 9: cell 8 has no candidate left, and 8 and 9
        // can only go in cell 7.
        int[] puzzle = new int[81];
        for (int col = 0; col < 7; col++)
        {
            puzzle[col] = col + 1;
        }
        puzzle[4 * 9 + 8] = 8;
        puzzle[5 * 9 + 8] = 9;
        var solver = new LogicSolver(puzzle);

        Assert.False(solver.Solve(Technique.XYWing));
        Assert.Equal(0, solver.Values[8]);
    }

    [Fact]
    public void Values_IsACopy()
    {
        var solver = new LogicSolver(TestGrids.Puzzle);

        solver.Values[TestGrids.FirstEmpty] = 9;

        Assert.Equal(0, solver.Values[TestGrids.FirstEmpty]);
    }

    [Fact]
    public void Constructor_RejectsUnknownGridSize()
    {
        Assert.Throws<ArgumentException>(() => new LogicSolver(new int[80]));
    }

    private static void AssertAgreesWith(int[] solution, int[] values)
    {
        for (int cell = 0; cell < values.Length; cell++)
        {
            if (values[cell] != 0)
            {
                Assert.Equal(solution[cell], values[cell]);
            }
        }
    }
}
