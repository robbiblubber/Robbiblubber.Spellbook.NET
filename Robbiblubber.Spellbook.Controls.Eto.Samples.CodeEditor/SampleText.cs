namespace Robbiblubber.Spellbook.Controls.Samples.CodeEditing;

using System.Text;



/// <summary>This class provides the texts of the sample.</summary>
internal static class SampleText
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal constants                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>SQL script with everything the editor has to cope with.</summary>
	internal const string SCRIPT = """
		/* Customers and orders
		   This comment reaches over several lines. Remove the end mark and watch the colors below. */
		CREATE TABLE customers (
			id INTEGER NOT NULL PRIMARY KEY,
			name NVARCHAR(100) NOT NULL,	-- a tab before this comment
			"home town" VARCHAR(50) DEFAULT 'Wien',
			balance DECIMAL(12, 2) DEFAULT 0.00
		);

		INSERT INTO customers (id, name, "home town") VALUES (1, 'Zoë Müller', 'Größenwahnstraße 5');
		INSERT INTO customers (id, name, "home town") VALUES (2, '山田太郎', '東京');
		INSERT INTO customers (id, name, "home town") VALUES (3, 'Emoji 👩‍💻 and 🇦🇹 are one character each', NULL);

		SELECT c.id, c.name, COUNT(o.id) AS orders, SUM(o.amount) AS total
			FROM customers c
			LEFT JOIN orders o ON o.customer_id = c.id AND o.created BETWEEN @from AND @to
			WHERE c.name LIKE 'A%' OR (c.balance >= 1000 AND c.balance < 2.5e6)
			GROUP BY c.id, c.name
			HAVING COUNT(o.id) > 3
			ORDER BY total DESC;

		-- This is a long line to try word wrap and horizontal scrolling: SELECT a.first_column, a.second_column, b.third_column, b.fourth_column FROM first_table a JOIN second_table b ON b.id = a.id;
		UPDATE customers SET name = 'A string
		over two lines' WHERE id = :id;
		""";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a large script.</summary>
	/// <param name="lines">Number of lines.</param>
	/// <returns>Returns the script.</returns>
	internal static string CreateLarge(int lines)
	{
		StringBuilder rval = new();

		for(int i = 1; i < lines; i++)
		{
			if((i % 10) == 1) { rval.Append("-- Block ").Append(i).Append('\n'); continue; }
			rval.Append("INSERT INTO measurements (id, sensor, value, created) VALUES (").Append(i).Append(", 'Sensor ").Append(i % 97).Append("', ").Append(i * 0.25m).Append(", @created);\n");
		}
		rval.Append("COMMIT;");

		return rval.ToString();
	}
}
