namespace Robbiblubber.Spellbook.Controls.UnitTests.Passwords;

using NUnit.Framework;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the password rating of the <see cref="PasswordStrengthIndicator"/>.</summary>
[TestFixture]
public class PasswordRaterTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Empty passwords have no strength.</summary>
	[Test]
	public void RatesEmptyPasswords()
	{
		Assert.That(_PasswordRater._Rate(null), Is.EqualTo(PasswordStrength.NONE));
		Assert.That(_PasswordRater._Rate(string.Empty), Is.EqualTo(PasswordStrength.NONE));
	}


	/// <summary>Common passwords are very weak, also with substitutions and appended digits or symbols.</summary>
	[Test]
	public void RatesCommonPasswordsVeryWeak()
	{
		Assert.That(_PasswordRater._IsCommon("password"), Is.True);
		Assert.That(_PasswordRater._IsCommon("P@ssw0rd"), Is.True);
		Assert.That(_PasswordRater._IsCommon("password123!"), Is.True);
		Assert.That(_PasswordRater._IsCommon("Vz9#qL2!mT"), Is.False);

		Assert.That(_PasswordRater._Rate("P@ssw0rd"), Is.EqualTo(PasswordStrength.VERY_WEAK));
	}


	/// <summary>Repetitions, sequences, keyboard runs and years are predictable.</summary>
	[Test]
	public void MarksPredictableCharacters()
	{
		Assert.That(_PasswordRater._MarkPredictable("aaaa"), Is.EqualTo(new bool[] { false, true, true, true }));
		Assert.That(_PasswordRater._MarkPredictable("abcd"), Is.EqualTo(new bool[] { false, true, true, true }));
		Assert.That(_PasswordRater._MarkPredictable("qwer"), Is.EqualTo(new bool[] { false, true, true, true }));
		Assert.That(_PasswordRater._MarkPredictable("x1987"), Is.EqualTo(new bool[] { false, false, true, true, true }));
		Assert.That(_PasswordRater._MarkPredictable("xQ7"), Is.EqualTo(new bool[] { false, false, false }));
	}


	/// <summary>The character pool grows with every character class.</summary>
	[Test]
	public void ComputesPoolSize()
	{
		Assert.That(_PasswordRater._GetPoolSize("abc"), Is.EqualTo(26));
		Assert.That(_PasswordRater._GetPoolSize("aBc"), Is.EqualTo(52));
		Assert.That(_PasswordRater._GetPoolSize("aB1"), Is.EqualTo(62));
		Assert.That(_PasswordRater._GetPoolSize("aB1!"), Is.EqualTo(95));
		Assert.That(_PasswordRater._GetPoolSize("ä"), Is.EqualTo(100));
		Assert.That(_PasswordRater._GetPoolSize(string.Empty), Is.EqualTo(1));
	}


	/// <summary>Longer and more varied passwords are stronger; predictable parts count less.</summary>
	[Test]
	public void RatesByEntropy()
	{
		Assert.That(_PasswordRater._GetBits(string.Empty), Is.Zero);
		Assert.That(_PasswordRater._GetBits("Vz9#qL2!mT"), Is.GreaterThan(_PasswordRater._GetBits("Vz9#qL")));
		Assert.That(_PasswordRater._GetBits("xkcdxkcdxkcd"), Is.LessThan(_PasswordRater._GetBits("xkcdmqzvbnrt")));

		Assert.That(_PasswordRater._Rate("Vz9#qL"), Is.LessThan(_PasswordRater._Rate("Vz9#qL2!mTr7$wK")));
		Assert.That(_PasswordRater._Rate("Vz9#qL2!mTr7$wKp4&nX"), Is.EqualTo(PasswordStrength.VERY_STRONG));
	}
}
