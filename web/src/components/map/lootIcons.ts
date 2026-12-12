export const LOOT = new Map<string, string>([
  ['codelockedhackablecrate', 'Hackable Crate'],
  ['codelockedhackablecrate_oilrig', 'Oil Rig Hackable Crate'],
  ['codelockedhackablecrate_ghostship', 'Ghost Ship Hackable Crate'],
  ['crate_elite', 'Elite Crate'],
  ['crate_underwater_advanced', 'Underwater Crate'],
  ['crate_normal', 'Military Crate'],
  ['crate_normal_2', 'Normal Crate'],
  ['crate_mine', 'Mine Crate'],
  ['crate_tools', 'Tool Box'],
  ['crate_ammunition', 'Ammunition Crate'],
  ['crate_fuel', 'Fuel Crate'],
  ['crate_medical', 'Lab Medical Crate'],
  ['crate_normal_2_medical', 'Medical Crate'],
  ['crate_normal_2_food', 'Food Crate'],
  ['foodbox', 'Food Box'],
  ['crate_basic', 'Basic Box'],
  ['crate_underwater_basic', 'Underwater Box'],
  ['trash-pile-1', 'Trash Pile Box'],
  ['barrel', 'Barrel'],
  ['oil_barrel', 'Oil Barrel'],
])

const sharedIcons: Record<string, string> = {
  codelockedhackablecrate_oilrig: 'codelockedhackablecrate',
  codelockedhackablecrate_ghostship: 'codelockedhackablecrate',
}

export const lootIcon = (key: string) => `/loot/${sharedIcons[key] ?? key}.png`
