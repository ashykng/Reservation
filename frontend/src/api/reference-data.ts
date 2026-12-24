import { createApiClient } from "./api-client";
import type { Province, ReferenceCategory, ReferenceValue, WeekdayOption } from "./types";

export async function getSalonReferenceOptions(): Promise<{ provinces: Province[]; weekdays: WeekdayOption[] }> {
	const provincesApi = createApiClient();
	await provincesApi.client.getProvinces();
	const provinces = provincesApi.getResponseBody<Province[]>();

	const categoriesApi = createApiClient();
	await categoriesApi.client.getCatStatuses();
	const categories = categoriesApi.getResponseBody<ReferenceCategory[]>();
	const weekdayCategory = categories.find((category) => category.code === "weekday" && category.isActive);
	if (!weekdayCategory) throw new Error("دسته‌بندی روزهای هفته در داده‌های پایه پیدا نشد.");

	const valuesApi = createApiClient();
	await valuesApi.client.getBaseInfos(weekdayCategory.id);
	const values = valuesApi.getResponseBody<ReferenceValue[]>();
	const weekdays = values
		.filter((value) => value.isActive)
		.map((value) => ({ value: Number(value.code), label: value.name }))
		.filter((value) => Number.isInteger(value.value) && value.value >= 0 && value.value <= 6);
	return { provinces: provinces.filter((province) => province.isActive), weekdays };
}