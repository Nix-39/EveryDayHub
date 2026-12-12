using EveryDayHub.Models;
using EveryDayHub.Services;
using Spectre.Console;

namespace EveryDayHub.UI;

public static class FridgeMenu
{// Stores food items for the fridge menu
	private static readonly DataStore<FoodItem> _foodStore =
		new DataStore<FoodItem>("Data/fooditems.json");
	public static void Run()
	{// Load saved food items when opening the fridge menu
	 // Load existing data or start with an empty fridge
		if (File.Exists("Data/fooditems.json"))
		{
			if (!_foodStore.LoadFromJson())
			{
				AnsiConsole.MarkupLine(
					$"[red]Kunde inte läsa matvarorna: {Markup.Escape(_foodStore.LastError)}[/]"
				);
				Pause.Wait();
				return;
			}
		}
		bool running = true;

		while (running)
		{
			// Show the fridge menu options
			var choice = AnsiConsole.Prompt(
				new SelectionPrompt<string>()
					.Title("Kylskåpet")
					.AddChoices(
						"Visa alla matvaror",
						"Lägg till matvara",
						"Ändra matvara",
						"Ta bort matvara",
						"Bäst före-koll",
						"Vad kan vi laga?",
						"Tillbaka"
					));

			// Handle the selected option
			switch (choice)
			{
				case "Visa alla matvaror":
					ShowAllItems();
					Pause.Wait();
					break;

				case "Lägg till matvara":
					AddFoodItem();
					Pause.Wait();
					break;

				case "Ändra matvara":
					EditFoodItem();
					Pause.Wait();
					break;

				case "Ta bort matvara":
					DeleteFoodItem();
					Pause.Wait();
					break;

				case "Bäst före-koll":
					ShowExpirationWarnings();
          Pause.Wait();
          break;
          
				case "Vad kan vi laga?":
					ShowAvailableRecipes();
					Pause.Wait();
					break;

				case "Tillbaka":
					running = false;
					break;
			}
		}

	}
	private static void EditFoodItem()
	{
		// Get all existing food items
		var items = _foodStore.GetAll();

		// Check if there are any items to edit
		if (items.Count == 0)
		{
			AnsiConsole.MarkupLine(
				"[yellow]Det finns inga matvaror att ändra.[/]"
			);
			return;
		}

		// Let the user select a food item to edit
		var selectedItem = AnsiConsole.Prompt(
			new SelectionPrompt<FoodItem>()
				.Title("Välj matvara att ändra:")
				.UseConverter(item => $"{item.Id} - {item.Name}")
				.AddChoices(items)
		);

		// Check if the selected item is stored in the fridge
		if (selectedItem is FridgeItem fridgeItem)
		{
			// Ask for a valid new quantity
			int newQuantity;

			do
			{
				newQuantity = AnsiConsole.Ask<int>("Ange nytt antal:");

				if (newQuantity < 0)
				{
					AnsiConsole.MarkupLine(
						"[red]Antalet kan inte vara negativt.[/]"
					);
				}
			}
			while (newQuantity < 0);

			// Update the selected item's quantity
			fridgeItem.Quantity = newQuantity;
		}
		// Edit the availability of a pantry item
		else if (selectedItem is Pantry pantryItem)
		{
			pantryItem.InStock = AnsiConsole.Confirm(
				"Finns matvaran hemma?"
			);
		}

		// Save the updated food item to JSON
		if (_foodStore.SaveToJson())
		{
			AnsiConsole.MarkupLine(
				"[green]Matvaran har uppdaterats![/]"
			);

			if (!Logger.Log("Update", $"Food item updated: {selectedItem.Name}"))
			{
				AnsiConsole.MarkupLine("[yellow]Kunde inte spara loggen.[/]");
			}
		}
		else
		{
			AnsiConsole.MarkupLine(
				$"[red]Kunde inte spara ändringen: {Markup.Escape(_foodStore.LastError)}[/]"
			);
		}
	}
	private static void DeleteFoodItem()
	{
		// Get all existing food items
		var items = _foodStore.GetAll();

		// Check if there are any items to delete
		if (items.Count == 0)

		{
			AnsiConsole.MarkupLine(
				"[yellow]Det finns inga matvaror att ta bort.[/]"
			);
			return;
		}
		// Let the user select a food item to delete
		var selectedItem = AnsiConsole.Prompt(
			new SelectionPrompt<FoodItem>()
				.Title("Välj matvara att ta bort:")
				.UseConverter(item => $"{item.Id} - {item.Name}")
				.AddChoices(items)
		);
		// Ask the user to confirm deletion
		bool confirmDelete = AnsiConsole.Confirm(
			$"Är du säker på att du vill ta bort {Markup.Escape(selectedItem.Name)}?"
		);

		if (!confirmDelete)
		{
			AnsiConsole.MarkupLine(
				"[yellow]Borttagningen avbröts.[/]"
			);
			return;
		}
		// Remove the selected food item
		bool isRemoved = _foodStore.RemoveItem(selectedItem);

		if (isRemoved)
		{
			// Save the updated list after removing the item
			if (_foodStore.SaveToJson())
			{
				AnsiConsole.MarkupLine(
					"[green]Matvaran har tagits bort![/]"
				);

				if (!Logger.Log("Delete", $"Food item deleted: {selectedItem.Name}"))
				{
					AnsiConsole.MarkupLine("[yellow]Kunde inte spara loggen.[/]");
				}
			}
			else
			{
				AnsiConsole.MarkupLine(
					$"[red]Kunde inte spara ändringen: {Markup.Escape(_foodStore.LastError)}[/]"
				);
			}

		}
		else
		{
			AnsiConsole.MarkupLine(
				"[red]Kunde inte ta bort matvaran.[/]"
			);
		}
	}
	private static void ShowAllItems()
	{
		// Get all food items from the DataStore
		var items = _foodStore.GetAll();

		// Check if the fridge is empty
		if (items.Count == 0)
		{
			AnsiConsole.MarkupLine("[yellow]Inga matvaror finns ännu.[/]");
			return;
		}
		// Create a table to display food items
		var table = new Table();

		table.AddColumn("Namn");
		table.AddColumn("Typ");
		table.AddColumn("Tillgänglig");
		// Show quantity and expiration date
		table.AddColumn("Antal");
		table.AddColumn("Utgångsdatum");

		foreach (var item in items)
		{
			// Get quantity and expiration date for fridge items
			string quantity = "-";
			string expirationDate = "-";

			if (item is FridgeItem fridgeItem)
			{
				quantity = fridgeItem.Quantity.ToString();
				expirationDate = fridgeItem.ExpirationDate.ToString("yyyy-MM-dd");
			}

			// Add the food item to the table
			table.AddRow(
				item.Name,
				item.GetType().Name,
				item.IsAvailable ? "Ja" : "Nej",
				quantity,
				expirationDate
			);
		}

		AnsiConsole.Write(table);
	}
	private static void AddFoodItem()
	{
		// Ask the user to select a food category
		var category = AnsiConsole.Prompt(
			new SelectionPrompt<string>()
				.Title("Välj typ av matvara:")
				.AddChoices(
					"Mejeri",
					"Grönsak",
					"Kött",
					"Skafferi"
				)
		);

		// Ask for a valid food item name
		string name;

		do
		{
			name = AnsiConsole.Ask<string>("Ange matvarans namn:").Trim();

			if (string.IsNullOrWhiteSpace(name) || !name.Any(char.IsLetter))
			{
				AnsiConsole.MarkupLine(
					"[red]Namnet måste innehålla minst en bokstav.[/]"
				);
			}
		}
		while (string.IsNullOrWhiteSpace(name) || !name.Any(char.IsLetter));


		// Ask for quantity only for fridge items

		int quantity = 0;
		if (category != "Skafferi")
		{
			// Keep asking until the quantity is valid
			do
			{
				quantity = AnsiConsole.Ask<int>("Ange antal:");

				if (quantity < 0)
				{
					AnsiConsole.MarkupLine(
						"[red]Antalet kan inte vara negativt.[/]"
					);
				}
			}
			while (quantity < 0);
		}



		// Ask for expiration date only for fridge items
		DateTime expirationDate = DateTime.MinValue;

		if (category != "Skafferi")
		{
			while (true)
			{
				string dateInput = AnsiConsole.Ask<string>(
					"Ange utgångsdatum (åååå-mm-dd):"
				);

				// Validate the exact date format
				bool isValid = DateTime.TryParseExact(
					dateInput,
					"yyyy-MM-dd",
					System.Globalization.CultureInfo.InvariantCulture,
					System.Globalization.DateTimeStyles.None,
					out expirationDate
				);

				if (!isValid)
				{
					AnsiConsole.MarkupLine(
						"[red]Ogiltigt datum! Ange datum i formatet åååå-mm-dd.[/]"
					);
					continue;
				}

				// Warn if the best-before date has passed
				if (expirationDate.Date < DateTime.Today)
				{
					AnsiConsole.MarkupLine(
						"[yellow]Varning! Bäst före-datumet har passerat.[/]"
					);
					AnsiConsole.MarkupLine(
						"[yellow]Kontrollera datumet och matvarans skick.[/]"
					);
				}

				break;
			}
		}


		// Check if a pantry item is in stock
		bool inStock = false;

		if (category == "Skafferi")
		{
			inStock = AnsiConsole.Confirm(
				"Finns matvaran hemma?"
			);
		}

		// Generate a unique ID for the new food item
		var items = _foodStore.GetAll();

		int newId = items.Count == 0
			? 1
			: items.Max(item => item.Id) + 1;

		if (category == "Skafferi")
		{
			// Create a new pantry item
			var pantryItem = new Pantry
			{
				Id = newId,
				Name = name,
				InStock = inStock
			};

			_foodStore.AddItem(pantryItem);
		}
		else if (category == "Mejeri")
		{
			// Create a new dairy item
			var dairyItem = new Dairy
			{
				Id = newId,
				Name = name,
				Quantity = quantity,
				ExpirationDate = expirationDate
			};

			_foodStore.AddItem(dairyItem);
		}
		else if (category == "Grönsak")
		{
			// Create a new vegetable item
			var vegetableItem = new Vegetable
			{
				Id = newId,
				Name = name,
				Quantity = quantity,
				ExpirationDate = expirationDate
			};

			_foodStore.AddItem(vegetableItem);
		}
		else if (category == "Kött")
		{
			// Create a new meat item
			var meatItem = new Meat
			{
				Id = newId,
				Name = name,
				Quantity = quantity,
				ExpirationDate = expirationDate
			};

			_foodStore.AddItem(meatItem);
		}
		// Save all food items to the JSON file
		if (_foodStore.SaveToJson())
		{
			AnsiConsole.MarkupLine("[green]Matvaran har sparats![/]");

			if (!Logger.Log("Create", $"Food item added: {name}"))
			{
				AnsiConsole.MarkupLine("[yellow]Kunde inte spara loggen.[/]");
			}
		}
		else
		{
			AnsiConsole.MarkupLine(
				$"[red]Kunde inte spara matvaran: {Markup.Escape(_foodStore.LastError)}[/]"
			);
		}
	}
	// Show food items that are expired or close to expiration
	private static void ShowExpirationWarnings()
	{
		var fridgeItems = _foodStore.GetAll()
			.OfType<FridgeItem>()
			.Where(item =>
				item.ExpirationDate.Date <=
				DateTime.Today.AddDays(item.WarningDays))
			.OrderBy(item => item.ExpirationDate)
			.ToList();
		// Show a message if there are no expiration warnings
		if (fridgeItems.Count == 0)
		{
			AnsiConsole.MarkupLine(
				"[green]Inga matvaror behöver kontrolleras just nu.[/]"
			);
			return;
		}
		// Create a table for expiration warnings
		var table = new Table();

		table.AddColumn("Matvara");
		table.AddColumn("Utgångsdatum");
		table.AddColumn("Status");
		// Add each food item to the warning table
		foreach (var item in fridgeItems)
		{
			string status;

			if (item.ExpirationDate.Date < DateTime.Today)
			{
				status = "[red]Passerat - kontrollera varan[/]";
			}
			else
			{
				status = "[yellow]Snart - kontrollera varan[/]";
			}

			table.AddRow(
				Markup.Escape(item.Name),
				item.ExpirationDate.ToString("yyyy-MM-dd"),
				status
			);
		}
		// Display the expiration warning table
		AnsiConsole.Write(table);
	}



	private static void ShowAvailableRecipes()
	{
		// Create a store for recipes.
		var recipeStore = new DataStore<Recipe>("Data/recipes.json");

		// Load recipes from the JSON file.
		if (!recipeStore.LoadFromJson())
		{
			AnsiConsole.MarkupLine(
				$"[red]{Markup.Escape(recipeStore.LastError)}[/]"
			);
			return;
		}

		// Get all loaded recipes.
		var recipes = recipeStore.GetAll();

		// Get all available food items.
		var availableItems = _foodStore.GetAll()
			.Where(item => item.IsAvailable)
			.ToList();

		// Display the number of available items and recipes.
		AnsiConsole.MarkupLine(
			$"[green]Tillgängliga matvaror: {availableItems.Count}[/]"
		);

		AnsiConsole.MarkupLine(
			$"[green]Antal recept: {recipes.Count}[/]"
		);

		// Find recipes where every ingredient is available.
		var possibleRecipes = recipes
			.Where(recipe => recipe.Ingredients.All(ingredient =>
				availableItems.Any(item =>
					item.Name.Equals(
						ingredient,
						StringComparison.OrdinalIgnoreCase
					)
				)
			))
			.ToList();

		// Display the number of recipes we can make.
		AnsiConsole.MarkupLine(
			$"[green]Möjliga recept: {possibleRecipes.Count}[/]"
		);

		if (possibleRecipes.Count == 0)
		{
			AnsiConsole.MarkupLine("[yellow]Inga recept kan lagas just nu.[/]");
			return;
		}

		// Create a table for recipes we can make.
		var table = new Table();
		table.AddColumn("Recept");
		table.AddColumn("Tillagningstid");

		// Add each available recipe to the table.
		foreach (var recipe in possibleRecipes)
		{
			table.AddRow(
				Markup.Escape(recipe.Name),
				$"{recipe.CookingTimeMinutes} min"
			);
		}

		// Display the table.
		AnsiConsole.Write(table);

	}
}
