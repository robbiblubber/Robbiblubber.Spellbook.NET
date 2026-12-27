namespace Robbiblubber.Spellbook.Controls.Samples.MarkdownViewing;



/// <summary>This class provides the texts of the sample.</summary>
internal static class SampleText
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal constants                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Article with everything the view supports.</summary>
	internal const string ARTICLE = """
		# Orders and customers

		This article shows what the view can do. Try to **select across headings, lists and tables**, copy with `Ctrl+C` or as Markdown
		with `Ctrl+Shift+C`, and zoom with `Ctrl` and the mouse wheel. Jump to [the table](#sizes-and-prices).

		## Text

		*Italic*, **bold**, ***both***, ~~struck through~~, `inline code` and a [link to the project](https://robbiblubber.org) in one
		paragraph. Umlauts äöüß, 山田太郎 and emoji 👩‍💻 are selected as whole characters.\
		This line follows a hard line break.

		## Lists

		- First item with a longer text that is wrapped when the window is narrow, so that you can see that the second row starts below
		  the first one and not below the bullet
		- Second item
		  - Nested item with `code`
		  - Another one
		    1. Numbered
		    2. inside
		- [x] Finished task
		- [ ] Open task

		1. Read the script
		2. Run it:

		   ```sql
		   /* A comment over
		      two lines */
		   SELECT c.name, COUNT(*) AS orders
		   	FROM customers c JOIN orders o ON o.customer_id = c.id
		   	WHERE o.created >= @from
		   	GROUP BY c.name;
		   ```

		3. Check the result

		## Quotes and alerts

		> A quote with **bold** text.
		>
		> > And a quote inside.

		> [!NOTE]
		> The order of the rows is not guaranteed.

		> [!WARNING]
		> `DELETE` without `WHERE` removes *all* rows.

		## Images

		![Diagram of the tables](Images/tables.png)

		[![Red](Images/red.png)](https://example.org) ![Green](Images/green.png) ![Blue](Images/blue.png)
		![An image from the network is not loaded](https://example.org/image.png)

		### Sizes and prices

		| Product | Description | Size | Price |
		|:--------|-------------|:----:|------:|
		| Pen | Writes in **blue** and in black, and is long enough to be wrapped in a narrow window | S | 1.20 |
		| Notebook | See [the shop](https://example.org) | M | 12.50 |
		| Desk | ![Green](Images/green.png) | XL | 1,250.00 |

		---

		The end.
		""";

	/// <summary>Answer of the conversation.</summary>
	internal const string ANSWER = """
		You can count the orders per customer with a **`LEFT JOIN`**, so that customers without orders are part of the result, too:

		```sql
		SELECT c.id, c.name, COUNT(o.id) AS orders
			FROM customers c
			LEFT JOIN orders o ON o.customer_id = c.id
			GROUP BY c.id, c.name
			ORDER BY orders DESC;
		```

		Some hints:

		- `COUNT(o.id)` counts only existing orders, `COUNT(*)` would return **1** for customers without orders.
		- An index on `orders.customer_id` helps with large tables.

		| id | name | orders |
		|---:|------|-------:|
		| 7 | Zoë | 42 |
		| 3 | Müller | 17 |
		| 9 | Huber | 0 |

		Do you also want the *total amount*?
		""";
}
