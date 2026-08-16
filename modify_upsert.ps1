$lines = Get-Content 'd:\ASP.NET Core\Ecom Website\Dripyard\Areas\Admin\Views\Product/Upsert.cshtml'
$newLines = @()
$sizeSection = @(
    '',
    '            <!-- Size Selection Section -->',
    '            <div class="form-group">',
    '                <label class="font-weight-bold">Product Sizes & Stock</label>',
    '                <div id="sizesContainer">',
    '                    @if (Model.Sizes != null && Model.Sizes.Any())',
    '                    {',
    '                        @for (int i = 0; i < Model.Sizes.Count; i++)',
    '                        {',
    '                            <div class="size-row row mb-2" data-index="@i">',
    '                                <div class="col-md-5">',
    '                                    <label>Size</label>',
    '                                    <input type="text" name="Sizes[@i].Size" value="@Model.Sizes[i].Size" class="form-control" placeholder="e.g., S, M, L, XL or 8, 9, 10" />',
    '                                </div>',
    '                                <div class="col-md-5">',
    '                                    <label>Stock</label>',
    '                                    <input type="number" name="Sizes[@i].Stock" value="@Model.Sizes[i].Stock" class="form-control" placeholder="Quantity" min="0" />',
    '                                </div>',
    '                                <div class="col-md-2">',
    '                                    <label>&nbsp;</label>',
    '                                    <button type="button" class="btn btn-danger form-control remove-size" onclick="removeSize(this)">×</button>',
    '                                </div>',
    '                            </div>',
    '                        }',
    '                    }',
    '                </div>',
    '                <button type="button" class="btn btn-primary mt-2" onclick="addSize()">+ Add Size</button>',
    '            </div>',
    ''
)
foreach ($line in $lines) {
    $newLines += $line
    if ($line -match 'asp-validation-for="Product\.BrandId"') {
        $newLines += $sizeSection
    }
}
Set-Content 'd:\ASP.NET Core\Ecom Website\Dripyard\Areas\Admin\Views\Product/Upsert.cshtml' -Value $newLines
Write-Host 'File updated successfully'
