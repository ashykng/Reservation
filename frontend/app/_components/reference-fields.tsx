"use client";

import { useState } from "react";

import { getCitiesAction } from "@/app/actions";
import type { City, Province } from "@/src/api/types";

type ProvinceCityFieldsProps = {
	provinces: Province[];
	initialCity?: string | null;
};

export function ProvinceCityFields({ provinces, initialCity }: ProvinceCityFieldsProps) {
	const [provinceId, setProvinceId] = useState("");
	const [cities, setCities] = useState<City[]>([]);
	const [city, setCity] = useState(initialCity ?? "");
	const [loading, setLoading] = useState(false);
	const [error, setError] = useState("");

	async function handleProvinceChange(value: string) {
		setProvinceId(value);
		setCities([]);
		setCity("");
		setError("");
		if (!value) return;

		setLoading(true);
		const result = await getCitiesAction(value);
		setLoading(false);
		if (result.error) {
			setError(result.error);
			return;
		}
		setCities((result.data ?? []).filter((item) => item.isActive));
	}

	return (
		<>
			<label className="grid gap-2 text-sm font-medium text-slate-700">
				<span>استان</span>
				<select className="field" disabled={loading} onChange={(event) => void handleProvinceChange(event.target.value)} value={provinceId}>
					<option value="">انتخاب استان (اختیاری)</option>
					{provinces.map((province) => <option key={province.id} value={province.id}>{province.name}</option>)}
				</select>
			</label>
			<label className="grid gap-2 text-sm font-medium text-slate-700">
				<span>شهر</span>
				<select className="field" name="city" onChange={(event) => setCity(event.target.value)} value={city}>
					<option value="">{loading ? "در حال دریافت شهرها…" : provinceId ? "انتخاب شهر (اختیاری)" : "ابتدا استان را انتخاب کنید"}</option>
					{initialCity && !provinceId && <option value={initialCity}>{initialCity} (شهر فعلی)</option>}
					{cities.map((item) => <option key={item.id} value={item.name}>{item.name}</option>)}
				</select>
				{error && <span className="text-xs text-rose-700" role="alert">{error}</span>}
			</label>
		</>
	);
}
