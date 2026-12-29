'use strict';
const tabs=['Start','Host','Load','Join','Settings','Quit','Profiles','Name','NewProfile'];
// Walks the main menu with Tab in both directions and with the arrows: Up and Down stay in a column and come back to its
// start, Left and Right change the column.
async function check(send,observe,requireTrue){
  const walk=async(key,label,controls)=>{
    for(const control of controls){
      await send('tap',key);requireTrue((await observe(label+'-'+control.toLowerCase())).focusedControl===control,label.toUpperCase().replace('-','_')+'_FOCUS '+control);
    }
  };
  await walk('Tab','tab',[...tabs.slice(1),'Start']);
  await send('down','Shift_L');
  try{await walk('Tab','shift-tab',[...tabs.slice(1).reverse(),'Start']);}finally{await send('up','Shift_L');}
  await walk('Down','down',['Load','Settings','Start']);
  await walk('Up','up',['Settings','Load','Start']);
  await walk('Right','right',['Host']);
  await walk('Down','down-right',['Join','Quit','Host']);
  await walk('Up','up-right',['Quit']);
  await walk('Left','left',['Settings']);
  await walk('Down','down-again',['Start']);
}
module.exports={check};
